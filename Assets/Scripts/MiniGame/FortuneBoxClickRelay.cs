using UnityEngine;
using UnityEngine.EventSystems;

public class FortuneBoxClickRelay : MonoBehaviour, IPointerClickHandler
{
    public FortuneMiniGameController controller;

    private void Awake()
    {
        if (controller == null)
            controller = GetComponentInParent<FortuneMiniGameController>(true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (controller != null)
            controller.OnFortuneBoxClick();
    }
}
