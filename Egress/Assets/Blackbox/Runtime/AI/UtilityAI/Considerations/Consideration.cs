using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Considerations {
    public abstract class Consideration : ScriptableObject {
        public abstract float Evaluate(AIContext aiContext);
    }
}