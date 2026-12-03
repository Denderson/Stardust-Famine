using RWCustom;
using UnityEngine;

namespace Stardust.Anchors;

// ofc not final version but I think it looks nice
public class AnchorFade : CosmeticSprite
{
    public const int rampUpTime = 40;

    public const int rampDownTime = 60;

    public Vector2 setPos;

    public int counter;

    public float fade;

    public float lastFade;

    public bool RampingDown => counter >= rampUpTime;

    public AnchorFade(Vector2 pos)
    {
        this.pos = pos;
        lastPos = pos;
        setPos = pos;
    }

    public override void Update(bool eu)
    {
        base.Update(eu);
        pos = setPos;

        lastFade = fade;
        counter++;
        if (counter < rampUpTime)
        {
            fade = Custom.SCurve((float)counter / rampUpTime, 0.6f);
        }
        else
        {
            fade = 1f - Mathf.Clamp01((float)(counter - rampUpTime) / rampDownTime);
        }

        if (counter > rampUpTime + rampDownTime)
        {
            Destroy();
        }
    }

    public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        sLeaser.sprites = new FSprite[1];
        sLeaser.sprites[0] = new FSprite("Futile_White")
        {
            shader = rCam.game.rainWorld.Shaders["FlatLight"],
            color = new Color(1f, 0.3f, 0.3f)
        };
        AddToContainer(sLeaser, rCam, null);
    }

    public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;
        float currentFade = Mathf.Lerp(lastFade, fade, timeStacker);

        sLeaser.sprites[0].scale = Mathf.Lerp(2f, 25f, currentFade);
        sLeaser.sprites[0].alpha = currentFade;
        sLeaser.sprites[0].SetPosition(drawPos);

        base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
    }

    public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
    {
        newContainer ??= rCam.ReturnFContainer("Bloom");
        foreach (FSprite sprite in sLeaser.sprites)
        {
            sprite.RemoveFromContainer();
            newContainer.AddChild(sprite);
        }
    }
}