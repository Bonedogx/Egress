// using Unity.Cinemachine;
// using UnityEngine;
//
// namespace Egress.Scripts.Player.PlayerCamera {
//     public class CameraModeManager : CinemachineCameraManagerBase{
//         #region Inspector Fields
//
//         [Header("Child Cameras")] [Tooltip("Over the shoulder camera used outside combat")] 
//         [SerializeField] private CinemachineCamera explorationCamera;
//
//         [Tooltip("Orbital follow camera used during combat.")]
//         [SerializeField] private CinemachineCamera combatCamera;
//         
//         #endregion
//         
//         #region CinemachineManagerBase Implementation
//         
//         protected override CinemachineVirtualCameraBase ChooseCurrentCamera(Vector3 worldUp, float deltaTime) {
//             
//         }
//         
//         #endregion
//     }
// }