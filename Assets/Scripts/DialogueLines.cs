using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static DialogueLines;

[System.Serializable]
public class DialogueLines
{
    public string lineText = "";
    public float textSpeed = 20f;
    public CharacterName characterName;
    public enum CharacterName
    {
        DrRavin,
        Ned,
        NPC,
        Phone,
        Unknown,
        Empty
    }

    public bool cameraSwitchOnLine = false;
}

public static class NameList
{
    public static string NameString(this CharacterName charName) => charName switch
    {
        CharacterName.DrRavin => "Dr. Ravin",
        CharacterName.Ned => "Ned",
        CharacterName.NPC => "NPC",
        CharacterName.Phone => "Phone",
        CharacterName.Unknown => "???",
        CharacterName.Empty => "",
        _ => charName.ToString()
    };
}