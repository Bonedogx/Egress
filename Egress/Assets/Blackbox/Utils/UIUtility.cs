using UnityEngine;
using UnityEngine.EventSystems;

namespace Blackbox.Utils {
    public static class UIUtility {
        public static void EnableCanvasGroupInteraction(CanvasGroup canvasGroup) {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        public static void DisableCanvasGroupInteraction(CanvasGroup canvasGroup) {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        
        public static void SetUIToSelectedGameObject(GameObject target) {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
            EventSystem.current.firstSelectedGameObject = target;
        }
    }
}