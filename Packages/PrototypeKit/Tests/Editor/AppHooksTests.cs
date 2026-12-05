using NUnit.Framework;
using UnityEngine;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class AppHooksTests
    {
        [Test]
        public void CopyToClipboard_ByDefault_SetsTheSystemClipboard()
        {
            if (Application.isBatchMode)
            {
                Assert.Ignore("A batchmode Editor has no system clipboard.");
            }

            var saved = GUIUtility.systemCopyBuffer;
            try
            {
                AppHooks.CopyToClipboard("prototype kit clipboard test");

                Assert.That(
                    GUIUtility.systemCopyBuffer,
                    Is.EqualTo("prototype kit clipboard test")
                );
            }
            finally
            {
                GUIUtility.systemCopyBuffer = saved;
            }
        }

        [Test]
        public void Quit_HasADefault()
        {
            Assert.That(AppHooks.Quit, Is.Not.Null);
        }
    }
}
