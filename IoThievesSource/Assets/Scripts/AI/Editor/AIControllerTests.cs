using System.Text.RegularExpressions;
using AI.AI_States;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace AI
{
    public class AIControllerTests
    {
        [Test]
        public void StunnedWhileSuspicious_GuardStillReturnsToPatrol()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy_WithAI.prefab");
            GameObject guard = Object.Instantiate(prefab);

            try
            {
                AIController ai = guard.GetComponentInChildren<AIController>();
                ai.Initialize();

                ai.ChangeState(AINames.Patrol);
                ai.ChangeState(AINames.Suspicious);

                // If this were accepted, the guard would later return to a search that never ends
                ai.ChangeState(AINames.DeviceHacked);
                Assert.IsInstanceOf<SuspiciousState>(ai.CurrentState);

                ai.ChangeState(AINames.StunnedState);
                Assert.IsInstanceOf<StunnedState>(ai.CurrentState);

                // The stun effect is removed with Destroy(), which Unity only allows in play mode
                LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
                ai.PreviousState();
                Assert.IsInstanceOf<SuspiciousState>(ai.CurrentState);

                ai.PreviousState();
                Assert.IsInstanceOf<PatrolState>(ai.CurrentState);
            }
            finally
            {
                Object.DestroyImmediate(guard);
            }
        }
    }
}
