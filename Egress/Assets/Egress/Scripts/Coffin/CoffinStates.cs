using Blackbox.FSM;
using Blackbox.Logger;
using UnityEngine;

namespace Egress.Scripts.Coffin {
    public class DetachedState : IState {
        public void OnEnter() {
            CustomLogger.Log(true, "Coffin has entered Detached State");
        }

        public void OnExit() {
        }

        public void Update() {
        }

        public void FixedUpdate() {
        }
    }

    public class RecallingState : IState {
        private readonly Transform coffin;
        private readonly Rigidbody playerRb;

        public bool TeleportComplete { get; private set; }

        public RecallingState(Transform coffin, Rigidbody playerRb) {
            this.coffin = coffin;
            this.playerRb = playerRb;
        }

        public void OnEnter() {
            CustomLogger.Log(true, "Coffin has entered Recalling State");
            playerRb.linearVelocity = Vector3.zero;
            playerRb.position = coffin.position;
            TeleportComplete = true;
        }

        public void OnExit() => TeleportComplete = false;

        public void Update() {
        }

        public void FixedUpdate() {
        }
    }

    public class FollowingState : IState {
        public void OnEnter() {
            CustomLogger.Log(true, "Coffin has entered Following State");
        }

        public void OnExit() {
        }

        public void Update() {
        }

        public void FixedUpdate() {
        }
    }

    public class DraggingState : IState {
        public void OnEnter() {
            CustomLogger.Log(true, "Coffin has entered Dragging State");
        }

        public void OnExit() {
        }

        public void Update() {
        }

        public void FixedUpdate() {
        }
    }

    public class CarriedState : IState {
        private readonly Transform backSocket;
        private readonly Rigidbody rb;

        public CarriedState(Rigidbody rb, Transform backSocket) {
            this.rb = rb;
            this.backSocket = backSocket;
        }

        public void OnEnter() {
            CustomLogger.Log(true, "Coffin has entered Carried State");
            rb.isKinematic = true;
        }

        public void OnExit() {
            rb.isKinematic = false;
        }

        public void Update() {
        }

        public void FixedUpdate() {
            rb.MovePosition(backSocket.position);
            rb.MoveRotation(backSocket.rotation);
        }
    }

    public class ThrownState : IState {
        public void OnEnter() {
            CustomLogger.Log(true, "Coffin has entered Thrown State");
        }

        public void OnExit() {
        }

        public void Update() {
        }

        public void FixedUpdate() {
        }
    }

    public class SwingingState : IState {
        public void OnEnter() {
            CustomLogger.Log(true, "Coffin has entered Swinging State");
        }

        public void OnExit() {
        }

        public void Update() {
        }

        public void FixedUpdate() {
        }
    }

    public class AttachedState : IState {
        private readonly GameObject coffinObject;
        private readonly Rigidbody rb;
        private readonly Rigidbody playerRb;
        private readonly Transform coffin;
        private readonly Transform player;
        private readonly float maxDistance;
        private readonly CoffinRopeVisual rope;

        private const float TautThreshold = 0.85f;
        private SpringJoint joint;

        public bool IsTaut { get; private set; }
        public float Tautness { get; private set; }

        public AttachedState(GameObject coffinObject, Rigidbody rb, Rigidbody playerRb, Transform coffin,
            Transform player, float maxDistance, CoffinRopeVisual rope) {
            this.coffinObject = coffinObject;
            this.rb = rb;
            this.playerRb = playerRb;
            this.coffin = coffin;
            this.player = player;
            this.maxDistance = maxDistance;
            this.rope = rope;
        }

        public void OnEnter() {
            var stray = coffinObject.GetComponent<SpringJoint>();
            if (stray != null) Object.Destroy(stray);

            joint = coffinObject.AddComponent<SpringJoint>();
            joint.connectedBody = playerRb;
            joint.maxDistance = maxDistance;
            joint.spring = 10f;
            joint.damper = 5f;
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = new Vector3(0f, 1f, 0f);
            rope?.Show();
        }

        public void OnExit() {
            if (joint != null) Object.Destroy(joint);
            rope?.Hide();
        }

        public void Update() {
            float distance = Vector3.Distance(coffin.position, player.position);
            Tautness = Mathf.Clamp01(distance / maxDistance);
            IsTaut = Tautness >= TautThreshold;
            rope?.Draw(coffin.position, player.position, Tautness);
        }

        public void FixedUpdate() { }
    }
}