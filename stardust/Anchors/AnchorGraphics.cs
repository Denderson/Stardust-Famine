using UnityEngine;

namespace Stardust.Anchors;

public class AnchorGraphics : CosmeticSprite
{
    public Anchor owner;

    public const int bodySprite = 0;

    public const int totalSprites = 1;

    public Color bodyColor = new(1f, 0f, 0f);

    public AnchorGraphics(Anchor owner)
    {
        this.owner = owner;
        room = owner.room;
        pos = owner.pos;
        lastPos = pos;
    }

    public override void Update(bool eu)
    {
        base.Update(eu);
        lastPos = owner.lastPos;
        pos = owner.pos;
        if (owner == null || owner.slatedForDeletetion || owner.room != room)
        {
            Destroy();
            return;
        }
    }

    public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        sLeaser.sprites = new FSprite[totalSprites];
        sLeaser.sprites[bodySprite] = new FSprite("Circle20")
        {
            color = bodyColor
        };
        AddToContainer(sLeaser, rCam, null);
    }

    public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;
        drawPos.y += Mathf.Sin((owner.animationCounter + timeStacker) / 20f) * 3f;

        float talkGlow = Mathf.Lerp(owner.lastTalking, owner.talking, timeStacker);

        FSprite body = sLeaser.sprites[bodySprite];
        body.SetPosition(drawPos);
        body.scale = 1f + talkGlow * 0.2f * Mathf.Sin((owner.animationCounter + timeStacker) / 3f);
        body.alpha = owner.fadeOutCounter > 0 ? Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(owner.fadeOutCounter / (float)Anchor.fadeOutDuration)) : 1f;

        // glow on talk will be moved to the glowy parts of anchors or tied to their shaders, this is just test, anchors wont be a red floating circle on release

        base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
    }

    public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
    {
        newContainer ??= rCam.ReturnFContainer("Items");
        foreach (FSprite sprite in sLeaser.sprites)
        {
            sprite.RemoveFromContainer();
            newContainer.AddChild(sprite);
        }
    }
}