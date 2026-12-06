using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Runtime.AI.EQS.Generators;
using Blackbox.Runtime.AI.EQS.Tests;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS {
    /// <summary>
    /// Asset Definition of an Environment query : One geneator, multiple tests, and optional agent strategy (how the agent uses this query).
    /// </summary>
    [CreateAssetMenu(fileName = "Query", menuName = "Blackbox/EQS/Query")]
    public class EnvironmentQueryAsset : ScriptableObject {
        #region Inspector Fields
        [Title("Environment Query SO")]
        [LabelText("Generator Base")]
        [SerializeField] private EQSGeneratorBase generator;
        
        [LabelText("List of EQS Tests")]
        [SerializeField] private List<EQSTestBase> tests = new List<EQSTestBase>();
        
        [LabelText("Agent Strategy")]
        [SerializeField] private EqsAgentStrategy agentStrategy =  EqsAgentStrategy.Continuous;
        #endregion
        
        #region Private Fields
        private float waitDuration = 1f;
        private bool runOnce = false;
        #endregion
        
        #region Public Properties
        public EQSGeneratorBase Generator => generator;
        public IReadOnlyList<IEQSTest> Tests => tests;
        public EqsAgentStrategy AgentStrategy => agentStrategy;
        public float WaitDuration => waitDuration;
        public bool RunOnce => runOnce;
        #endregion
        
        #region Public API | Run
        public EQSRunResult Run(EQSContext context) {
            return EQSExecutor.Run(this, context);
        }
        #endregion
    }
}