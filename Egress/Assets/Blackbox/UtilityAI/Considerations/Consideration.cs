using Blackbox.RunTime.Systems.UtilityAI;
using UnityEngine;

namespace Blackbox.UtilityAI.Considerations {
    public abstract class Consideration : ScriptableObject {
        public abstract float Evaluate(AIContext aiContext);
    }
}