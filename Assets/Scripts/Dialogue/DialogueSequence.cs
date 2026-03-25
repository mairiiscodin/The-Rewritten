using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueSequence", menuName = "Game/Dialogue Sequence")]
public class DialogueSequence : ScriptableObject
{
    [System.Serializable]
    public class DialogueLine
    {
        public Sprite portraitImage;
        public string characterName = "";
        public Sprite dialoguePanel;
        [TextArea(2, 6)]
        public string text = "";
        [Tooltip("Bật hiệu ứng paper shake (rung từng ký tự) cho dòng này.")]
        public bool enablePaperShake = true;
    }

    public List<DialogueLine> lines = new List<DialogueLine>();
}
