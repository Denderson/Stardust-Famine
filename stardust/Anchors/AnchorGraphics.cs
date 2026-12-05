using Stardust.Anchors.Ripplespace;
using UnityEngine;
using static Stardust.Enums;

namespace Stardust.Anchors;
public class AnchorGraphics : CosmeticSprite
{
    public Anchor owner;

    public const int placeholderSprite = 0;
    public const int placeholderTotalSprites = 1;

    public static readonly Color placeholderColor = new(1f, 0f, 0f);

    public const float talkPulseStrength = 0.2f;
    public const float talkPulseSpeed = 3f;

    public const float fadedAlpha = 0.4f;
    public static AnchorGraphics Create(Anchor owner)
    {
        return owner.Data.type switch
        {
            AnchorID.Ripplespace => new RipplespaceAnchorGraphics(owner),
            _ => new AnchorGraphics(owner),
        };
    }

    public AnchorGraphics(Anchor owner)
    {
        this.owner = owner;
        room = owner.room;
        pos = owner.pos;
        lastPos = pos;
    }
    public float FadeAlpha
    {
        get
        {
            if (owner.fadeOutCounter <= 0)
            {
                return 1f;
            }
            float progress = Mathf.Clamp01(owner.fadeOutCounter / (float)Anchor.fadeOutDuration);
            return Mathf.Lerp(1f, fadedAlpha, progress);
        }
    }

    public override void Update(bool eu)
    {
        base.Update(eu);

        if (owner == null || owner.slatedForDeletetion || owner.room != room)
        {
            Destroy();
            return;
        }

        lastPos = owner.lastPos;
        pos = owner.pos;
    }

    public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        InitiateBodySprites(sLeaser, rCam);
        AddToContainer(sLeaser, rCam, null);
    }

    public virtual void InitiateBodySprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        sLeaser.sprites = new FSprite[placeholderTotalSprites];
        sLeaser.sprites[placeholderSprite] = new FSprite("Circle20")
        {
            color = placeholderColor
        };
    }

    public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        if (!slatedForDeletetion && room == rCam.room)
        {
            DrawBodySprites(sLeaser, rCam, timeStacker, camPos);
        }
        base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
    }

    public virtual void DrawBodySprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;

        float talk = Mathf.Lerp(owner.lastTalking, owner.talking, timeStacker);

        FSprite body = sLeaser.sprites[placeholderSprite];
        body.SetPosition(drawPos);
        body.scale = 1f + talk * talkPulseStrength * Mathf.Sin((owner.animationCounter + timeStacker) / talkPulseSpeed);
        body.alpha = FadeAlpha;
    }

    public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
    {
        newContainer ??= rCam.ReturnFContainer("Foreground");
        foreach (FSprite sprite in sLeaser.sprites)
        {
            sprite.RemoveFromContainer();
            newContainer.AddChild(sprite);
        }
    }
}