using UnityEngine;
using TMPro;
using System.Collections.Generic;
using Core.Events;
using Core.Managers;
using Core.Services;

namespace Gameplay.Dialogue
{
    public sealed class DialogueController : MonoBehaviour, IDialogueController
    {
        [SerializeField] TextMeshProUGUI nameText, dialogueText;
        [Tooltip("The visual dialogue box root. Toggled instead of this GameObject so the controller stays alive to reopen it.")]
        [SerializeField] GameObject dialogueBox;
        [SerializeField] float typeSpeed = 10f;
        [SerializeField] float baseTypeDelay = 0.1f;

        readonly Queue<string> paragraphs = new();
        bool typing, conversationEnded, conversationOpen;
        string currentText = string.Empty;
        System.Threading.CancellationTokenSource? typeCts;

        float TypeDelay => baseTypeDelay / typeSpeed;

        void Awake() => ServiceLocator.Register<IDialogueController>(this);

        void OnEnable()
        {
            // A re-enabled controller must not resume in a half-finished skip state.
            typing = false;
            conversationEnded = false;
            conversationOpen = false;
        }

        void OnDisable()
        {
            bool wasOpen = conversationOpen;
            CancelTyping();
            ResetConversationState();
            if (dialogueBox != null) dialogueBox.SetActive(false);
            // A disabled/unloaded controller must release the Dialogue game state.
            if (wasOpen)
                EventBus.Raise(new DialogueStateChangedEvent(false));
        }

        void OnDestroy()
        {
            CancelTyping();
            if (ReferenceEquals(ServiceLocator.Get<IDialogueController>(), this))
                ServiceLocator.Unregister<IDialogueController>();
        }

        public void DisplayNextParagraph(DialogueData dialogue, AudioClip? sound = null)
        {
            if (typing)
            {
                CancelTyping();
                if (dialogueText != null) dialogueText.maxVisibleCharacters = currentText.Length;
                typing = false;
                return;
            }
            if (paragraphs.Count == 0)
            {
                if (conversationEnded)
                {
                    EndConversation();
                    return;
                }
                StartConversation(dialogue, sound);
                if (paragraphs.Count == 0)
                {
                    EndConversation();
                    return;
                }
            }

            currentText = paragraphs.Dequeue();
            _ = TypeTextAsync(currentText);
            if (paragraphs.Count == 0) conversationEnded = true;
        }

        void StartConversation(DialogueData dialogue, AudioClip? sound)
        {
            conversationOpen = true;
            if (dialogueBox != null) dialogueBox.SetActive(true);
            EventBus.Raise(new DialogueStateChangedEvent(true));
            ServiceLocator.Get<IAudioManager>()?.PlaySound(sound);
            if (nameText != null) nameText.text = dialogue.speakerName;
            foreach (var p in dialogue.paragraphs) paragraphs.Enqueue(p);
        }

        void EndConversation()
        {
            CancelTyping();
            bool wasOpen = conversationOpen;
            ResetConversationState();
            if (dialogueBox != null) dialogueBox.SetActive(false);
            if (wasOpen)
                EventBus.Raise(new DialogueStateChangedEvent(false));
        }

        void ResetConversationState()
        {
            paragraphs.Clear();
            conversationEnded = false;
            conversationOpen = false;
            typing = false;
            currentText = string.Empty;
        }

        void CancelTyping()
        {
            if (typeCts == null) return;
            typeCts.Cancel();
            typeCts.Dispose();
            typeCts = null;
        }

        async Awaitable TypeTextAsync(string text)
        {
            CancelTyping();
            typeCts = new();
            var token = typeCts.Token;
            typing = true;
            if (dialogueText == null)
            {
                typing = false;
                return;
            }
            dialogueText.text = text;
            dialogueText.maxVisibleCharacters = 0;

            try
            {
                int visible = 0;
                float elapsed = 0f;
                while (visible < text.Length)
                {
                    if (token.IsCancellationRequested) return;
                    // Unscaled: dialogue runs at timeScale 0, so scaled waits would freeze the typewriter.
                    if (TypeDelay <= 0f)
                    {
                        visible = text.Length;
                    }
                    else
                    {
                        elapsed += Time.unscaledDeltaTime;
                        while (visible < text.Length && elapsed >= TypeDelay)
                        {
                            elapsed -= TypeDelay;
                            visible++;
                        }
                    }
                    dialogueText.maxVisibleCharacters = visible;
                    await Awaitable.NextFrameAsync(token);
                }
            }
            catch (System.OperationCanceledException)
            {
                return;
            }
            // Only the newest task clears the flag; a skipped line restarts typing immediately.
            if (!token.IsCancellationRequested) typing = false;
        }
    }
}
