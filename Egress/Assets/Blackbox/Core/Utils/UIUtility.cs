using UnityEngine;
using UnityEngine.EventSystems;

namespace Blackbox.Core.Utils {
    public static class UIUtility {
        /// <summary>
        /// Enables a Canvas Group intractability to either true of false. . 
        /// </summary>
        /// <param name="canvasGroup">Canvas Group Component. </param>
        /// <param name="tOrF">Bool -> True of False</param>
        public static void EnableCanvasGroupInteraction(this CanvasGroup canvasGroup, bool tOrF) {
            canvasGroup.interactable = tOrF;
            canvasGroup.blocksRaycasts = tOrF;
        }
        
        /// <summary>
        ///  Sets a UI object to the selected GameObject in the EventSystem for easier selection when an UI object is enable/ opened. 
        /// </summary>
        /// <param name="target">GameObject with UI Components. [Can be a button etc...]</param>
        public static void SetUIToSelectedGameObject(this GameObject target) {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
            EventSystem.current.firstSelectedGameObject = target;
        }
    }
}