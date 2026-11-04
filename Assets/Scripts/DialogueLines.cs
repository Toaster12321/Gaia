using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class DialogueLines
{
    public string lineText = "";
    public float textSpeed = 20f;
    public CharacterName characterName;
    public enum CharacterName
    {
        GunGuy,
        MC,
        NPC,
        Phone,
        Unknown
    }
    public bool cameraSwitchOnLine = false;
}
