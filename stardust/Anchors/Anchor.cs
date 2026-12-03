using Stardust.SaveFile;
using System;
using UnityEngine;

namespace Stardust.Anchors;

public class Anchor : UpdatableAndDeletable
{
    public PlacedObject placedObject;

    public AnchorData Data
    {
        get
        {
            if (placedObject?.data is not AnchorData data)
            {
                throw new ArgumentException($"{nameof(PlacedObject)} was null or didn't contain a {nameof(AnchorData)} instance");
            }
            return data;
        }
    }

    public int animationCounter;

    public readonly int firstBodySprite;

    public readonly int firstAttachmentSprite;

    public readonly int firstEyeSprite;

    public readonly int distortionSprite;

    public readonly int totalSprites;

    public Vector2 targetPos;

    public Vector2 targetDir;

    public Vector2 pos;

    public Vector2 lastPos;

    public AnchorGraphics graphics;

    public AnchorFade fadeOut;

    public int fadeOutCounter;

    public const int fadeOutDuration = 80;

    public PositionedSoundEmitter voice;

    public float talking;

    public float lastTalking;

    public AnchorBehavior behavior;

    public float[] freqSamples = new float[64];

    private bool checkedActive;

    private bool meetingDone;

    public Anchor(PlacedObject placedObject, Room room)
    {
        this.room = room;
        this.placedObject = placedObject;
        pos = placedObject.pos;
        lastPos = pos;
        targetPos = pos;
        behavior = new AnchorBehavior(this);
    }

    public void StartDeactivate()
    {
        if (fadeOutCounter == 0)
        {
            fadeOutCounter = 1;
        }
    }

    public void AnchorMeetingFinished()
    {
        if (meetingDone) return;
        meetingDone = true;
        if (room?.game?.GetStorySession?.saveState?.deathPersistentSaveData != null)
        {
            room.game.GetStorySession.saveState.deathPersistentSaveData.SetAnchorMeeting(Data.type);
        }
    }

    public void DeactivateAnchor()
    {
        behavior?.Cleanup();
        graphics?.Destroy();
        graphics = null;
        voice = null;
        Destroy();
    }

    public override void Update(bool eu)
    {
        base.Update(eu);

        if (slatedForDeletetion) return;

        if (!checkedActive)
        {
            checkedActive = true;
            if (!AnchorData.Active(room.game, Data.type))
            {
                Destroy();
                return;
            }
            graphics = new AnchorGraphics(this);
            room.AddObject(graphics);
        }

        animationCounter++;

        if (placedObject != null)
        {
            targetPos = placedObject.pos;
            //targetDir = -(placedObject.data as PlacedObject.ResizableObjectData).handlePos.normalized;
        }

        lastPos = pos;
        pos = Vector2.Lerp(pos, targetPos, 0.1f);

        behavior?.Update();

        if (fadeOutCounter == 0 && behavior != null && behavior.Vanish)
        {
            StartDeactivate();
        }

        if (voice != null)
        {
            voice.alive = true;
            voice.pos = pos;
            if (voice.slatedForDeletetion)
            {
                voice = null;
            }
        }

        lastTalking = talking;
        talking = Mathf.MoveTowards(talking, (voice != null) ? 1f : 0f, 1f / 30f);

        if (behavior != null && behavior.NoticedPlayer && fadeOutCounter == 0)
        {
            foreach (AbstractCreature abstractPlayer in room.game.Players)
            {
                if (abstractPlayer.realizedCreature is Player player && player.room == room && player.graphicsModule is PlayerGraphics playerGraphics)
                {
                    playerGraphics.LookAtPoint(pos, 10000f);
                }
            }
        }

        if (fadeOutCounter > 0)
        {
            fadeOutCounter++;
        }
        if (fadeOutCounter > fadeOutDuration)
        {
            if (fadeOut == null)
            {
                fadeOut = new AnchorFade(pos);
                room.AddObject(fadeOut);
            }
            fadeOut.setPos = pos;
            if (fadeOut.RampingDown)
            {
                AnchorMeetingFinished();
                DeactivateAnchor();
            }
        }
    }
}