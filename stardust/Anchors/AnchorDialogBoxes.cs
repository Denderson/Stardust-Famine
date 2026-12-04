using HUD;
using System.Collections.Generic;
using UnityEngine;

namespace Stardust.Anchors;

public class AnchorDialogueBox : DialogBox
{
    public Vector2 pos;

    public AnchorDialogueBox(HUD.HUD hud, Vector2 pos) : base(hud)
    {
        this.pos = pos;
    }

    public AnchorDialogueBox(HUD.HUD hud, Vector2 pos, Color currentColor) : this(hud, pos)
    {
        this.currentColor = currentColor;
    }

    public static Vector2 DialogBox_DrawPos(On.HUD.DialogBox.orig_DrawPos orig, DialogBox self, float timeStacker)
    {
        Vector2 value = orig(self, timeStacker);
        if (self != null && self is AnchorDialogueBox box && box.pos != null)
        {
            return value + box.pos;
        }
        return value;
    }
}

public class AnchorDialogueBoxContainer
{
    public List<AnchorDialogueBox> Dialogs = [];
    public AnchorDialogueBox CreateDialog(HUD.HUD hud, string text, Vector2 pos, int extraLinger = 0)
    {
        AnchorDialogueBox dialog = new(hud, pos);

        dialog.NewMessage(text, extraLinger);

        hud.parts.Add(dialog);
        Dialogs.Add(dialog);

        return dialog;
    }

    public void RemoveDialog(HUD.HUD hud, AnchorDialogueBox dialog)
    {
        if (dialog == null) return;

        dialog.ClearSprites();

        hud.parts.Remove(dialog);
        Dialogs.Remove(dialog);
    }

    public void ClearAll(HUD.HUD hud)
    {
        foreach (AnchorDialogueBox dialog in Dialogs)
        {
            dialog.ClearSprites();
            hud.parts.Remove(dialog);
        }
        Dialogs.Clear();
    }
}