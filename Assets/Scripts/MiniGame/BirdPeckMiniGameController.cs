using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chuỗi mini game 2 bước cho Chim mổ Thóc:
/// - Bước 1: có rule Chim Mổ Thóc + Chim vào vị trí 1 => mở mini game 1.
/// - Hoàn thành bước 1 => thoại hậu bước 1 => mở khóa vị trí 2.
/// - Bước 2: Chị chạm vị trí 2 => thoại trước bước 2 => mở mini game 2.
/// - Hoàn thành bước 2 => ẩn trigger và không cho chạy lại.
/// </summary>
public class BirdPeckMiniGameController : MonoBehaviour
{
    [System.Serializable]
    public class StageConfig
    {
        [Header("Vi Tri Trigger")]
        [Tooltip("Mốc vị trí kích hoạt của bước này (1 ô lưới).")]
        public Transform triggerPoint;

        [Tooltip("Object hiển thị vùng trigger. Có thể để trống.")]
        public GameObject triggerVisual;

        [Header("Dieu Kien Trigger")]
        [Tooltip("ObjectName cần chạm vị trí trigger để kích hoạt bước này.")]
        public ObjectName triggerEntityObjectName = ObjectName.Chi;

        [Tooltip("Yêu cầu entity đang là isYou.")]
        public bool requireIsYou = true;

        [Tooltip("Bật để yêu cầu rule MỔ đang hoạt động.")]
        public bool requireMoRule;

        [Tooltip("Hunter trong rule MỔ.")]
        public ObjectName moRuleHunter = ObjectName.Chim;

        [Tooltip("Prey trong rule MỔ.")]
        public ObjectName moRulePrey = ObjectName.Thoc;

        [Header("Mini Game")]
        [Tooltip("MiniGameFish sẽ chạy khi trigger thỏa điều kiện.")]
        public MiniGameFish miniGame;

        [Tooltip("Stage index bên trong MiniGameFish.")]
        public int miniGameStageIndex = 0;

        [Tooltip("Keyword override cho MiniGameFish. Để trống sẽ dùng keyword của stage trong MiniGameFish.")]
        public string keywordOverride = "";

        [Header("Dialogue")]
        [Tooltip("Thoại chạy trước khi mở mini game của bước này.")]
        public DialogueSequence preStartDialogue;

        [Tooltip("Thoại chạy sau khi mini game bước này thắng và đóng.")]
        public DialogueSequence postWinDialogue;

        [Header("Hoan Tat")]
        [Tooltip("Ẩn triggerVisual khi bước này hoàn thành.")]
        public bool hideTriggerVisualOnComplete = true;

        [Tooltip("Danh sách object sẽ ẩn khi bước này hoàn thành.")]
        public List<GameObject> objectsToHideOnComplete = new List<GameObject>();

        [System.NonSerialized] public bool completed;
    }

    private enum FlowState
    {
        WaitingStage1,
        RunningStage1,
        WaitingStage2,
        RunningStage2,
        Completed
    }

    private enum StageKey
    {
        None,
        Stage1,
        Stage2
    }

    [Header("Stage 1 - Chim")]
    public StageConfig stage1 = new StageConfig
    {
        triggerEntityObjectName = ObjectName.Chim,
        requireIsYou = true,
        requireMoRule = true,
        moRuleHunter = ObjectName.Chim,
        moRulePrey = ObjectName.Thoc,
        miniGameStageIndex = 0
    };

    [Header("Stage 2 - Chi")]
    public StageConfig stage2 = new StageConfig
    {
        triggerEntityObjectName = ObjectName.Chi,
        requireIsYou = true,
        requireMoRule = false,
        miniGameStageIndex = 1
    };

    [Header("Flow")]
    [Tooltip("Ẩn trigger bước 2 cho đến khi bước 1 hoàn thành + thoại hậu bước 1 xong.")]
    public bool hideStage2UntilUnlocked = true;

    [Tooltip("Tắt component này khi hoàn thành cả 2 bước.")]
    public bool disableControllerWhenCompleted = true;

    private FlowState _flowState = FlowState.WaitingStage1;
    private StageKey _runningStage = StageKey.None;
    private MiniGameFish _activeMiniGame;
    private bool _activeMiniGameWon;
    private bool _isBusy;
    private bool _stage2Unlocked;

    private void Awake()
    {
        stage1.completed = false;
        stage2.completed = false;
        _flowState = FlowState.WaitingStage1;
        _stage2Unlocked = !hideStage2UntilUnlocked;
        ApplyStage2Visibility();
    }

    private void Start()
    {
        StartCoroutine(InitAfterFrame());
    }

    private IEnumerator InitAfterFrame()
    {
        yield return null;
        if (Application.isPlaying)
            TryProgressFlow();
    }

    private void OnEnable()
    {
        GameManager.OnMoveProcessed += OnMoveProcessed;
    }

    private void OnDisable()
    {
        GameManager.OnMoveProcessed -= OnMoveProcessed;
        UnsubscribeMiniGameEvents(_activeMiniGame);
        _activeMiniGame = null;
        _runningStage = StageKey.None;
        _activeMiniGameWon = false;
        _isBusy = false;
    }

    private void OnMoveProcessed()
    {
        TryProgressFlow();
    }

    public void CheckNow()
    {
        TryProgressFlow();
    }

    private void TryProgressFlow()
    {
        if (!Application.isPlaying)
            return;

        if (_isBusy || _activeMiniGame != null || GameManager.Instance == null)
            return;

        switch (_flowState)
        {
            case FlowState.WaitingStage1:
                if (CanTriggerStage(stage1))
                    StartCoroutine(StartStageFlow(StageKey.Stage1, stage1, FlowState.RunningStage1));
                break;

            case FlowState.WaitingStage2:
                if (_stage2Unlocked && CanTriggerStage(stage2))
                    StartCoroutine(StartStageFlow(StageKey.Stage2, stage2, FlowState.RunningStage2));
                break;
        }
    }

    private IEnumerator StartStageFlow(StageKey stageKey, StageConfig stage, FlowState runningState)
    {
        _isBusy = true;

        if (stage.preStartDialogue != null)
            yield return PlayDialogue(stage.preStartDialogue);

        bool opened = OpenMiniGameForStage(stageKey, stage, runningState);
        _isBusy = false;

        if (!opened)
            yield break;
    }

    private bool OpenMiniGameForStage(StageKey stageKey, StageConfig stage, FlowState runningState)
    {
        if (stage == null || stage.miniGame == null)
            return false;

        SubscribeMiniGameEvents(stage.miniGame);
        _runningStage = stageKey;
        _activeMiniGameWon = false;
        _flowState = runningState;

        if (string.IsNullOrWhiteSpace(stage.keywordOverride))
            stage.miniGame.OpenMiniGameForStage(stage.miniGameStageIndex);
        else
            stage.miniGame.OpenMiniGameForStage(stage.miniGameStageIndex, stage.keywordOverride);

        return true;
    }

    private bool CanTriggerStage(StageConfig stage)
    {
        if (stage == null || stage.completed)
            return false;

        if (stage.triggerPoint == null)
            return false;

        if (stage.miniGame == null)
            return false;

        if (stage.requireMoRule && !GameManager.Instance.HasActiveMoRule(stage.moRuleHunter, stage.moRulePrey))
            return false;

        return FindMatchedEntityOnStageTrigger(stage) != null;
    }

    private Entity FindMatchedEntityOnStageTrigger(StageConfig stage)
    {
        if (GameManager.Instance == null || stage == null)
            return null;

        Vector2Int triggerGridPos = WorldToGrid(stage.triggerPoint.position);
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();

        foreach (var entity in allEntities)
        {
            if (entity == null || entity.isText)
                continue;

            if (entity.objectName != stage.triggerEntityObjectName)
                continue;

            if (stage.requireIsYou && !entity.isYou)
                continue;

            var occupied = entity.GetOccupiedPositions();
            for (int i = 0; i < occupied.Count; i++)
            {
                if (occupied[i] == triggerGridPos)
                    return entity;
            }
        }

        return null;
    }

    private Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        if (GridManager.Instance != null)
            return GridManager.Instance.WorldToGrid(worldPosition);

        GridConfig cfg = FindGridConfigInEditor();
        if (cfg != null)
            return cfg.WorldToGrid(worldPosition);

        return new Vector2Int(Mathf.RoundToInt(worldPosition.x), Mathf.RoundToInt(worldPosition.y));
    }

    private GridConfig FindGridConfigInEditor()
    {
#if UNITY_EDITOR
        GridManager gm = FindFirstObjectByType<GridManager>();
        if (gm != null && gm.config != null)
            return gm.config;

        GridConfig[] configs = Resources.FindObjectsOfTypeAll<GridConfig>();
        if (configs != null && configs.Length > 0)
            return configs[0];
#endif
        return null;
    }

    private void SubscribeMiniGameEvents(MiniGameFish miniGame)
    {
        if (miniGame == null)
            return;

        if (_activeMiniGame == miniGame)
            return;

        UnsubscribeMiniGameEvents(_activeMiniGame);
        miniGame.OnMiniGameFishWin += OnMiniGameFishWin;
        miniGame.OnMiniGameFishClosed += OnMiniGameFishClosed;
        _activeMiniGame = miniGame;
    }

    private void UnsubscribeMiniGameEvents(MiniGameFish miniGame)
    {
        if (miniGame == null)
            return;

        miniGame.OnMiniGameFishWin -= OnMiniGameFishWin;
        miniGame.OnMiniGameFishClosed -= OnMiniGameFishClosed;
    }

    private void OnMiniGameFishWin(string completedKeyword)
    {
        _activeMiniGameWon = true;

        if (_runningStage == StageKey.Stage1)
            MarkStageCompleted(stage1);
        else if (_runningStage == StageKey.Stage2)
            MarkStageCompleted(stage2);
    }

    private void OnMiniGameFishClosed()
    {
        StageKey closedStage = _runningStage;
        bool stageWon = _activeMiniGameWon;

        UnsubscribeMiniGameEvents(_activeMiniGame);
        _activeMiniGame = null;
        _runningStage = StageKey.None;
        _activeMiniGameWon = false;

        if (!stageWon)
        {
            if (closedStage == StageKey.Stage1)
                _flowState = FlowState.WaitingStage1;
            else if (closedStage == StageKey.Stage2)
                _flowState = FlowState.WaitingStage2;

            return;
        }

        if (closedStage == StageKey.Stage1)
            StartCoroutine(AfterStage1Completed());
        else if (closedStage == StageKey.Stage2)
            StartCoroutine(AfterStage2Completed());
    }

    private IEnumerator AfterStage1Completed()
    {
        _isBusy = true;

        if (stage1.postWinDialogue != null)
            yield return PlayDialogue(stage1.postWinDialogue);

        _stage2Unlocked = true;
        ApplyStage2Visibility();
        _flowState = FlowState.WaitingStage2;
        _isBusy = false;

        TryProgressFlow();
    }

    private IEnumerator AfterStage2Completed()
    {
        _isBusy = true;

        if (stage2.postWinDialogue != null)
            yield return PlayDialogue(stage2.postWinDialogue);

        _flowState = FlowState.Completed;
        _isBusy = false;

        if (disableControllerWhenCompleted)
            enabled = false;
    }

    private IEnumerator PlayDialogue(DialogueSequence sequence)
    {
        if (sequence == null)
            yield break;

        InputHandler.Instance?.DisableInput();

        if (DialogueManager.Instance == null)
        {
            new GameObject("[DialogueManager]").AddComponent<DialogueManager>();
            yield return null;
        }

        if (DialogueManager.Instance == null)
        {
            InputHandler.Instance?.EnableInput();
            yield break;
        }

        bool completed = false;
        DialogueManager.Instance.StartDialogue(sequence, () => completed = true);

        while (!completed)
            yield return null;

        InputHandler.Instance?.EnableInput();
    }

    private void MarkStageCompleted(StageConfig stage)
    {
        if (stage == null)
            return;

        stage.completed = true;

        if (stage.hideTriggerVisualOnComplete && stage.triggerVisual != null)
            stage.triggerVisual.SetActive(false);

        if (stage.objectsToHideOnComplete == null)
            return;

        for (int i = 0; i < stage.objectsToHideOnComplete.Count; i++)
        {
            GameObject obj = stage.objectsToHideOnComplete[i];
            if (obj != null)
                obj.SetActive(false);
        }
    }

    private void ApplyStage2Visibility()
    {
        if (stage2 == null || stage2.triggerVisual == null)
            return;

        bool show = _stage2Unlocked && !stage2.completed;
        stage2.triggerVisual.SetActive(show);
    }
}
