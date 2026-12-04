using UnityEngine;

namespace Stardust.Anchors.Ripplespace;

public class RipplespaceAnchorGraphics : AnchorGraphics
{
    public const int cloakSprite = 0;
    public const int cloakTotalSprites = 1;

    public const float topWidth = 25f;
    public const float bottomWidth = 85f;
    public const float length = 210f;

    public const int rows = 12;
    public const int columns = 8;

    public const float upperRounding = 7f;
    public const float lowerArch = 10f;
    public const float edgeDarkness = 0.6f;

    public const float windStrength = 3f;
    public const float windSpeed = 0.03f;
    public const float windStartHeight = 0.2f;

    public const float dragStrength = 3f;
    public const float maxDrag = 15f;
    public const float dragDelay = 0.8f;

    public static bool testMovement = false;
    public const float testRange = 60f;
    public const float movementSpeed = 0.1f;

    public static readonly Color topColor = RainWorld.RippleGold;
    public static readonly Color bottomColor = RainWorld.RippleColor;

    public float drag;
    public float lastDrag;

    public int testCounter;
    public float test;
    public float lastTest;

    public RipplespaceAnchorGraphics(Anchor owner) : base(owner)
    {

    }

    public override void Update(bool eu)
    {
        base.Update(eu);

        if (slatedForDeletetion) return;

        if (testMovement)
        {
            testCounter++;
            lastTest = test;
            test = Mathf.Sin(testCounter * movementSpeed) * testRange;
            lastPos.x += lastTest;
            pos.x += test;
        }

        float horizontalSpeed = pos.x - lastPos.x;
        float targetDrag = Mathf.Clamp(-horizontalSpeed * dragStrength, -maxDrag, maxDrag);
        lastDrag = drag;
        drag = Mathf.Lerp(drag, targetDrag, (1 - dragDelay));
    }

    public static int VertexIndex(int row, int column)
    {
        return row * (columns + 1) + column;
    }

    public static TriangleMesh.Triangle[] BuildTriangles()
    {
        TriangleMesh.Triangle[] triangles = new TriangleMesh.Triangle[rows * columns * 2];
        int triangleIndex = 0;

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int topLeft = VertexIndex(row, column);
                int topRight = VertexIndex(row, column + 1);
                int bottomLeft = VertexIndex(row + 1, column);
                int bottomRight = VertexIndex(row + 1, column + 1);

                triangles[triangleIndex++] = new TriangleMesh.Triangle(topLeft, topRight, bottomLeft);
                triangles[triangleIndex++] = new TriangleMesh.Triangle(topRight, bottomRight, bottomLeft);
            }
        }

        return triangles;
    }

    public override void InitiateBodySprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        sLeaser.sprites = new FSprite[cloakTotalSprites];
        sLeaser.sprites[cloakSprite] = new TriangleMesh("Futile_White", BuildTriangles(), true);
    }

    public override void DrawBodySprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        Vector2 anchorScreenPos = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;
        TriangleMesh mesh = (TriangleMesh)sLeaser.sprites[cloakSprite];

        float idle = Mathf.Sin((owner.animationCounter + timeStacker) * windSpeed) * windStrength;
        float currentDrag = Mathf.Lerp(lastDrag, drag, timeStacker);

        for (int row = 0; row <= rows; row++)
        {
            float rowPos = row / (float)rows;
            float rowWidth = Mathf.Lerp(topWidth, bottomWidth, rowPos);

            float rowMovement = idle * Mathf.InverseLerp(windStartHeight, 1f, rowPos);
            float rowDrag = currentDrag * rowPos * rowPos;
            Color rowBaseColor = Color.Lerp(topColor, bottomColor, rowPos);

            float topRounding = Mathf.Pow((1f - rowPos), 2f);
            float bottomRounding = Mathf.Pow(rowPos, 2f);
            
            for (int column = 0; column <= columns; column++)
            {
                float sidePos = (column / (float)((columns) * 2f) - 1f);
                float edgeDist = Mathf.Pow(sidePos, 2f);
                float horizontalPos = sidePos * rowWidth * 0.5f + rowMovement + rowDrag;
                float verticalPos = - (length * rowPos) - (edgeDist * upperRounding * topRounding) + (edgeDist * lowerArch * bottomRounding);
                float brightness = Mathf.Lerp(1f, edgeDarkness, edgeDist);
                Color pointColor = new( rowBaseColor.r * brightness, rowBaseColor.g * brightness, rowBaseColor.b * brightness, rowBaseColor.a * FadeAlpha);

                int pointIndex = VertexIndex(row, column);
                mesh.MoveVertice(pointIndex, anchorScreenPos + new Vector2(horizontalPos, verticalPos));
                mesh.verticeColors[pointIndex] = pointColor;
            }
        }
    }
}