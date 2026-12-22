using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Core.Constants;
using Core.Events;
using Core.Services;
using Core.State;
using Gameplay.Dialogue;

namespace DragonBlaze.Tests
{
    public sealed class DialogueFlowTests
    {
        [UnityTest]
        public IEnumerator Typewriter_AdvancesWhileTimeScaleIsZero()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            var events = new List<bool>();
            void OnDialogue(DialogueStateChangedEvent e) => events.Add(e.Open);
            EventBus.Subscribe<DialogueStateChangedEvent>(OnDialogue);
            var data = CreateDialogue("Hello");
            var previousDialogue = ServiceLocator.Get<IDialogueController>();
            var created = CreateController(1000f, 0.1f);
            try
            {
                state?.ChangeState(GameState.Gameplay);
                created.controller.DisplayNextParagraph(data);

                Assert.AreEqual(0f, Time.timeScale, "Dialogue state should run at timeScale 0");
                yield return new WaitForSecondsRealtime(0.15f);

                Assert.AreEqual("Hello".Length, created.text.maxVisibleCharacters,
                    "typewriter must progress with unscaled timing while timeScale is 0");
                Assert.IsTrue(created.box.activeSelf, "dialogue box should stay open while typing");
                CollectionAssert.AreEqual(new[] { true }, events);
            }
            finally
            {
                EventBus.Unsubscribe<DialogueStateChangedEvent>(OnDialogue);
                DestroyCreated(created.root);
                RestoreDialogueService(previousDialogue);
                Object.DestroyImmediate(data);
                state?.ChangeState(GameState.Gameplay);
                Time.timeScale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator LastParagraph_AdvanceRevealsThenNextAdvanceCloses()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            var events = new List<bool>();
            void OnDialogue(DialogueStateChangedEvent e) => events.Add(e.Open);
            EventBus.Subscribe<DialogueStateChangedEvent>(OnDialogue);
            var data = CreateDialogue("First", "Last line");
            var previousDialogue = ServiceLocator.Get<IDialogueController>();
            var created = CreateController(0.1f, 1f);
            try
            {
                state?.ChangeState(GameState.Gameplay);
                // Open, typing the first paragraph.
                created.controller.DisplayNextParagraph(data);
                Assert.IsTrue(created.box.activeSelf);
                CollectionAssert.AreEqual(new[] { true }, events);

                // Skip first paragraph: reveals it without closing or advancing.
                created.controller.DisplayNextParagraph(data);
                Assert.AreEqual("First".Length, created.text.maxVisibleCharacters);
                Assert.IsTrue(created.box.activeSelf);
                CollectionAssert.AreEqual(new[] { true }, events);

                // Advance into the last paragraph while it is still typing.
                created.controller.DisplayNextParagraph(data);
                Assert.AreEqual("Last line", created.text.text);

                // The bug: pressing advance while the last paragraph types must reveal it, not close.
                created.controller.DisplayNextParagraph(data);
                Assert.AreEqual("Last line".Length, created.text.maxVisibleCharacters);
                Assert.IsTrue(created.box.activeSelf, "advance during last paragraph must reveal it, not close dialogue");
                CollectionAssert.AreEqual(new[] { true }, events);

                // Now fully shown: the next advance closes the conversation.
                created.controller.DisplayNextParagraph(data);
                Assert.IsFalse(created.box.activeSelf, "advance after the last paragraph is fully shown should close");
                CollectionAssert.AreEqual(new[] { true, false }, events);
            }
            finally
            {
                EventBus.Unsubscribe<DialogueStateChangedEvent>(OnDialogue);
                DestroyCreated(created.root);
                RestoreDialogueService(previousDialogue);
                Object.DestroyImmediate(data);
                state?.ChangeState(GameState.Gameplay);
                Time.timeScale = 1f;
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator OnDisable_CancelsTypingAndClosesDialogueState()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            Assert.IsNotNull(state, "GameStateManager should be bootstrapped");
            var events = new List<bool>();
            void OnDialogue(DialogueStateChangedEvent e) => events.Add(e.Open);
            EventBus.Subscribe<DialogueStateChangedEvent>(OnDialogue);
            var data = CreateDialogue("Still typing");
            var previousDialogue = ServiceLocator.Get<IDialogueController>();
            var created = CreateController(0.1f, 1f);
            try
            {
                state?.ChangeState(GameState.Gameplay);
                created.controller.DisplayNextParagraph(data);
                CollectionAssert.AreEqual(new[] { true }, events);

                created.root.SetActive(false);
                Assert.IsFalse(created.box.activeSelf, "disabling controller should hide the dialogue box");
                CollectionAssert.AreEqual(new[] { true, false }, events,
                    "disabling an open controller must emit DialogueStateChangedEvent(false)");

                yield return null;
                yield return new WaitForSecondsRealtime(0.05f);
                CollectionAssert.AreEqual(new[] { true, false }, events,
                    "cancelled typewriter must not emit extra dialogue state changes");
                Assert.AreNotEqual(GameState.Dialogue, state!.CurrentState,
                    "dialogue state must not stay stuck after controller disable");
            }
            finally
            {
                EventBus.Unsubscribe<DialogueStateChangedEvent>(OnDialogue);
                DestroyCreated(created.root);
                RestoreDialogueService(previousDialogue);
                Object.DestroyImmediate(data);
                state?.ChangeState(GameState.Gameplay);
                Time.timeScale = 1f;
            }
        }

        static DialogueData CreateDialogue(params string[] paragraphs)
        {
            var data = ScriptableObject.CreateInstance<DialogueData>();
            data.speakerName = "Tester";
            data.paragraphs = paragraphs;
            return data;
        }

        static (GameObject root, DialogueController controller, GameObject box, TextMeshProUGUI text) CreateController(
            float typeSpeed, float baseTypeDelay)
        {
            var root = new GameObject("DialogueControllerTest");
            var canvasGo = new GameObject("Canvas", typeof(Canvas));
            canvasGo.transform.SetParent(root.transform, false);
            var textGo = new GameObject("DialogueText", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            var box = new GameObject("DialogueBox");
            box.transform.SetParent(root.transform, false);

            var controller = root.AddComponent<DialogueController>();
            SetField(controller, "dialogueText", text);
            SetField(controller, "dialogueBox", box);
            SetField(controller, "typeSpeed", typeSpeed);
            SetField(controller, "baseTypeDelay", baseTypeDelay);
            return (root, controller, box, text);
        }

        static void DestroyCreated(GameObject root)
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        static void RestoreDialogueService(IDialogueController? previous)
        {
            if (previous != null) ServiceLocator.Register<IDialogueController>(previous);
            else ServiceLocator.Unregister<IDialogueController>();
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field {name} on {target.GetType().Name}");
            field!.SetValue(target, value);
        }
    }
}
