using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class CutsceneManager : MonoBehaviour
{
    [Header("Scene")]
    public string nextSceneName = "MainScence";

    [Tooltip("Ưu tiên chuyển scene qua SceneTransitionManager để có hiệu ứng chuyển cảnh.")]
    public bool useSceneTransition = true;

    [Tooltip("Nếu thiếu SceneTransitionManager thì fallback load thẳng scene.")]
    public bool allowDirectLoadFallback = true;

    private bool _isTransitioning;

    public void SkipToNextScene()
    {
        if (_isTransitioning)
            return;

        _isTransitioning = true;
        StartCoroutine(TransitionCoroutine());
    }

    public void OnSkipButtonClicked()
    {
        SkipToNextScene();
    }

    IEnumerator TransitionCoroutine()
    {
        yield return null;

        if (useSceneTransition && SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadScene(nextSceneName);
        else if (allowDirectLoadFallback)
            SceneManager.LoadScene(nextSceneName);
        else
            _isTransitioning = false;
    }
}
