using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class ButtonFxTests
    {
        private GameObject _canvas = null!;
        private GameObject _events = null!;

        [SetUp]
        public void SetUp()
        {
            _canvas = UiKit.CreateCanvas("FxCanvas").gameObject;
            _events = new GameObject("Events", typeof(EventSystem));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1;
            Object.Destroy(_canvas);
            Object.Destroy(_events);
        }

        private void Send<T>(GameObject target, ExecuteEvents.EventFunction<T> handler)
            where T : IEventSystemHandler =>
            ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current), handler);

        [UnityTest]
        public IEnumerator Hover_Grows_Press_Squashes_Exit_Returns_EvenWhilePaused()
        {
            var button = UiKit.Button(
                _canvas.transform,
                "Go",
                Vector2.zero,
                new Vector2(200, 80),
                Color.white,
                () => { }
            );
            var go = button.gameObject;
            Time.timeScale = 0;

            Send(go, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(go.transform.localScale.x, Is.EqualTo(ButtonFx.Hover).Within(0.003f));

            Send(go, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(go.transform.localScale.x, Is.EqualTo(ButtonFx.Press).Within(0.003f));

            Send(go, ExecuteEvents.pointerUpHandler);
            Send(go, ExecuteEvents.pointerExitHandler);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(go.transform.localScale.x, Is.EqualTo(1).Within(0.003f));
            Assert.That(go.transform.localScale.y, Is.EqualTo(go.transform.localScale.x));
        }

        [UnityTest]
        public IEnumerator Disable_ResetsTheScale()
        {
            var button = UiKit.Button(
                _canvas.transform,
                "Go",
                Vector2.zero,
                new Vector2(200, 80),
                Color.white,
                () => { }
            );
            var go = button.gameObject;
            Send(go, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(0.3f);
            Assume.That(go.transform.localScale.x, Is.GreaterThan(1.01f));

            go.SetActive(false);
            Assert.That(go.transform.localScale, Is.EqualTo(Vector3.one));
            go.SetActive(true);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(
                go.transform.localScale.x,
                Is.EqualTo(1).Within(0.003f),
                "re-enabled, it is no longer hovered"
            );
        }
    }
}
