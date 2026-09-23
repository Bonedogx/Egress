using System.Linq;
using Egress.Scripts.Player;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using State = Blackbox.HSM.Core.State;

public class PlayerStateDebugLabel : MonoBehaviour {
    #region Inspector Fields

    [SerializeField] private PlayerController player;
    [SerializeField] private TextMeshPro label;
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, 0f);
    [SerializeField] private Transform cameraTransform;

    #endregion

    #region Unity Lifecycle

    private void LateUpdate() {
        if (player == null || label == null) {
            return;
        }
        
        transform.position = player.transform.position + offset;

        if (cameraTransform != null) {
            transform.rotation = Quaternion.LookRotation(cameraTransform.forward, Vector3.up);
        }
        
        label.text = BuildStatePath(player.CurrentLeafState);
    }

    #endregion
    
    #region Private API

    private static string BuildStatePath(State leaf) {
        if (leaf == null) {
            return "<no state>";
        }
        
        var names = leaf.PathToRoot().Reverse().Select(s => s.GetType().Name);
        return string.Join(" > ", names);
    }
    #endregion
}