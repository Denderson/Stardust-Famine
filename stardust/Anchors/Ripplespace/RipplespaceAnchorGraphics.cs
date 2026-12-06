using System.Collections.Generic;
using RWCustom;
using UnityEngine;

namespace Stardust.Anchors.Ripplespace;

public class RipplespaceAnchorGraphics : AnchorGraphics
{

    public const float cloakTopWidth = 30f;
    public const float cloakBottomWidth = 80f;
    public const float cloakLength = 200f;
    public const int cloakMeshRows = 12;
    public const int cloakMeshColumns = 8;
    public const float cloakTopRounding = 7f;
    public const float cloakBottomRounding = 10f;
    public const float cloakEdgeDarkness = 0.55f;

    public const float bodyFadeStart = 0.2f;
    public const float bodyFadePower = 2.5f;

    public const int spineCount = 3;
    public const int spineSegments = 26;
    public const float spineAmplitude = 0.12f;
    public const int spineLoops = 3;
    public const float spineSegmentDeviation = 0.6f;
    public const float nerveWidth = 0.75f;
    public const float dimNerveAlpha = 0.8f;
    public const float brightNerveAlpha = 1f;

    public const float nerveMaxLight = 0.5f;

    public static readonly Color dimNerveColor = RainWorld.GoldRGB;
    public static readonly Color brightNerveColor = Color.white;

    public const int spineMinBranches = 3;
    public const int spineMaxBranches = 6;
    public const int spineBranchSegments = 3;
    public const float spineMinBranchLength = 15f;
    public const float spineMaxBranchLength = 25f;
    public const float spineBranchMinAngle = 15f;
    public const float spineBranchMaxAngle = 60f;
    public const float spineBranchAngleLimit = 80f;
    public const float spineBranchMinBend = 5f;
    public const float spineBranchMaxBend = 15f;
    public const float spineBranchMinAttach = 0.2f;
    public const float spineBranchMaxAttach = 0.7f;

    public const float spineGlowSize = 8f;
    public const float spineBranchGlowSize = 5f;

    public const float dimLightAlpha = 0.15f;
    public const float brightLightAlpha = 0.25f;
    public const float lightGrow = 0.5f;

    public const float glowSpeed = 0.02f;
    public const float idleGlowMin = 0.2f;
    public const float idleGlowMax = 0.4f;
    public const float talkGlowMin = 0.6f;
    public const float talkGlowMax = 1f;

    public const float headRad = 12f;
    public const float headHeight = 4f;
    public const float headGlowRad = 10f;
    public const float headGlowBoost = 1.4f;
    public const float headGlowDimAlpha = 0.15f;
    public const float headGlowBrightAlpha = 0.35f;

    public static bool distortionVisible = false;
    public const float distortionSize = 165f;
    public const float distortionAlpha = 0.3f;

    public const float windStrength = 3f;
    public const float windSpeed = 0.03f;
    public const float windStart = 0.5f;
    public const float dragStrength = 3f;
    public const float maxDrag = 14f;
    public const float dragResponse = 0.15f;

    public static bool testMovement = false;
    public const float testRange = 60f;
    public const float movementSpeed = 0.1f;

    public static readonly Color topColor = RainWorld.RippleGold;
    public static readonly Color bottomColor = RainWorld.RippleColor;

    public float drag;
    public float lastDrag;

    public int testCounter;
    public float testX;
    public float lastTestX;

    public List<Spine> spines;

    private int seed;

    public int Seed
    {
        get
        {
            return seed;
        }
        set
        {
            seed = value;
            GenerateNerves();
        }
    }

    public int DistortionSprite
    {
        get
        {
            return 0;
        }
    }

    public int HeadGlowSprite
    {
        get
        {
            return 1;
        }
    }

    public int HeadSprite
    {
        get
        {
            return 2;
        }
    }

    public int CloakSprite
    {
        get
        {
            return 3;
        }
    }

    public int SpineSprite(int spine)
    {
        return 4 + spine;
    }

    public int BranchSprite(int spine, int branch)
    {
        return 4 + spineCount + spine * spineMaxBranches + branch;
    }

    public int SpineGlowSprite(int spine)
    {
        return BranchSprite(spineCount, 0) + spine;
    }

    public int BranchGlowSprite(int spine, int branch)
    {
        return SpineGlowSprite(spineCount) + spine * spineMaxBranches + branch;
    }

    public int TotalSprites
    {
        get
        {
            return BranchGlowSprite(spineCount, 0);
        }
    }

    public RipplespaceAnchorGraphics(Anchor owner) : base(owner)
    {
        seed = Random.Range(0, int.MaxValue);
        GenerateNerves();
    }

    public void GenerateNerves()
    {
        Random.State state = Random.state;
        Random.InitState(seed);

        spines = [];
        for (int i = 0; i < spineCount; i++)
        {
            spines.Add(new Spine(i));
        }

        Random.state = state;
    }

    public static float FadeAmount(float progress)
    {
        return 1f - Mathf.Pow(Mathf.InverseLerp(bodyFadeStart, 1f, progress), bodyFadePower);
    }

    public static float SpineWave(int spine, int point)
    {
        int crossings = spineLoops + spine;
        float direction = spine % 2 == 0 ? 1f : -1f;
        return Mathf.Sin(Mathf.PI * crossings * point / (float)spineSegments) * direction;
    }

    public static float WindShift(float progress, float wind, float currentDrag)
    {
        return wind * Mathf.InverseLerp(windStart, 1f, progress) + currentDrag * progress * progress;
    }

    public override void Update(bool eu)
    {
        base.Update(eu);

        if (slatedForDeletetion)
        {
            return;
        }

        if (testMovement)
        {
            testCounter++;
            lastTestX = testX;
            testX = Mathf.Sin(testCounter * movementSpeed) * testRange;
            lastPos.x += lastTestX;
            pos.x += testX;
        }

        float horizontalSpeed = pos.x - lastPos.x;
        float targetDrag = Mathf.Clamp(-horizontalSpeed * dragStrength, -maxDrag, maxDrag);

        lastDrag = drag;
        drag = Mathf.Lerp(drag, targetDrag, dragResponse);
    }

    public static int CloakVertex(int row, int column)
    {
        return row * (cloakMeshColumns + 1) + column;
    }

    public static TriangleMesh.Triangle[] CloakTriangles()
    {
        TriangleMesh.Triangle[] triangles = new TriangleMesh.Triangle[cloakMeshRows * cloakMeshColumns * 2];
        int index = 0;

        for (int row = 0; row < cloakMeshRows; row++)
        {
            for (int column = 0; column < cloakMeshColumns; column++)
            {
                triangles[index++] = new TriangleMesh.Triangle(CloakVertex(row, column), CloakVertex(row, column + 1), CloakVertex(row + 1, column));
                triangles[index++] = new TriangleMesh.Triangle(CloakVertex(row, column + 1), CloakVertex(row + 1, column + 1), CloakVertex(row + 1, column));
            }
        }

        return triangles;
    }

    public static TriangleMesh.Triangle[] GlowTriangles(int segments)
    {
        TriangleMesh.Triangle[] triangles = new TriangleMesh.Triangle[segments * 4];
        int index = 0;

        for (int i = 0; i < segments; i++)
        {
            int left = i * 3;
            int center = left + 1;
            int right = left + 2;

            triangles[index++] = new TriangleMesh.Triangle(left, center, left + 3);
            triangles[index++] = new TriangleMesh.Triangle(center, center + 3, left + 3);
            triangles[index++] = new TriangleMesh.Triangle(center, right, center + 3);
            triangles[index++] = new TriangleMesh.Triangle(right, right + 3, center + 3);
        }

        return triangles;
    }

    public override void InitiateBodySprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        sLeaser.sprites = new FSprite[TotalSprites];

        sLeaser.sprites[DistortionSprite] = new FSprite("Futile_White")
        {
            shader = rCam.game.rainWorld.Shaders["GhostDistortion"],
            scale = distortionSize / 8f
        };

        sLeaser.sprites[HeadGlowSprite] = new FSprite("Futile_White")
        {
            shader = rCam.game.rainWorld.Shaders["FlatLight"]
        };

        sLeaser.sprites[HeadSprite] = new FSprite("Circle20")
        {
            scale = headRad / 10f
        };

        sLeaser.sprites[CloakSprite] = new TriangleMesh("Futile_White", CloakTriangles(), true);

        for (int spine = 0; spine < spineCount; spine++)
        {
            sLeaser.sprites[SpineSprite(spine)] = TriangleMesh.MakeLongMesh(spineSegments, false, true);

            sLeaser.sprites[SpineGlowSprite(spine)] = new TriangleMesh("Futile_White", GlowTriangles(spineSegments), true);

            for (int branch = 0; branch < spineMaxBranches; branch++)
            {
                sLeaser.sprites[BranchSprite(spine, branch)] = TriangleMesh.MakeLongMesh(spineBranchSegments, true, true);

                sLeaser.sprites[BranchGlowSprite(spine, branch)] = new TriangleMesh("Futile_White", GlowTriangles(spineBranchSegments), true);
            }
        }
    }

    public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContainer)
    {
        newContainer ??= rCam.ReturnFContainer("Foreground");

        for (int i = 0; i < sLeaser.sprites.Length; i++)
        {
            sLeaser.sprites[i].RemoveFromContainer();

            if (i == DistortionSprite)
            {
                rCam.ReturnFContainer("GrabShaders").AddChild(sLeaser.sprites[i]);
            }
            else
            {
                newContainer.AddChild(sLeaser.sprites[i]);
            }
        }
    }

    public static void DrawLongMesh(TriangleMesh mesh, NervePoint[] points, bool pointyTip, float startWidth, float endWidth, Color color)
    {
        int segments = points.Length - 1;

        for (int i = 0; i < segments; i++)
        {
            Vector2 a = points[i].pos;
            Vector2 b = points[i + 1].pos;
            Vector2 dir = Custom.DirVec(a, b);
            Vector2 perp = Custom.PerpendicularVector(dir);
            float overlap = Vector2.Distance(a, b) / 5f;
            float widthA = Mathf.Lerp(startWidth, endWidth, i / (float)segments);
            float widthB = Mathf.Lerp(startWidth, endWidth, (i + 1) / (float)segments);
            Color colorA = new(color.r, color.g, color.b, points[i].alpha);
            Color colorB = new(color.r, color.g, color.b, points[i + 1].alpha);

            mesh.MoveVertice(i * 4, a - perp * widthA - dir * overlap);
            mesh.MoveVertice(i * 4 + 1, a + perp * widthA - dir * overlap);
            mesh.verticeColors[i * 4] = colorA;
            mesh.verticeColors[i * 4 + 1] = colorA;

            if (pointyTip && i == segments - 1)
            {
                mesh.MoveVertice(i * 4 + 2, b);
                mesh.verticeColors[i * 4 + 2] = colorB;
            }
            else
            {
                mesh.MoveVertice(i * 4 + 2, b - perp * widthB + dir * overlap);
                mesh.MoveVertice(i * 4 + 3, b + perp * widthB + dir * overlap);
                mesh.verticeColors[i * 4 + 2] = colorB;
                mesh.verticeColors[i * 4 + 3] = colorB;
            }
        }
    }

    public static void DrawGlowMesh(TriangleMesh mesh, NervePoint[] points, float alphaScale, float startWidth, float endWidth, Color color)
    {
        int segments = points.Length - 1;

        for (int i = 0; i <= segments; i++)
        {
            Vector2 dir = Custom.DirVec(points[Mathf.Max(i - 1, 0)].pos, points[Mathf.Min(i + 1, segments)].pos);
            Vector2 perp = Custom.PerpendicularVector(dir);
            float width = Mathf.Lerp(startWidth, endWidth, i / (float)segments);
            Color centerColor = new(color.r, color.g, color.b, points[i].alpha * alphaScale);
            Color edgeColor = new(color.r, color.g, color.b, 0f);

            mesh.MoveVertice(i * 3, points[i].pos - perp * width);
            mesh.MoveVertice(i * 3 + 1, points[i].pos);
            mesh.MoveVertice(i * 3 + 2, points[i].pos + perp * width);
            mesh.verticeColors[i * 3] = edgeColor;
            mesh.verticeColors[i * 3 + 1] = centerColor;
            mesh.verticeColors[i * 3 + 2] = edgeColor;
        }
    }

    public static void DrawLight(FSprite light, Vector2 position, float rad, Color color, float alpha)
    {
        light.SetPosition(position);
        light.scale = rad / 8f;
        light.color = color;
        light.alpha = alpha;
    }

    public override void DrawBodySprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;

        float time = owner.animationCounter + timeStacker;
        float wind = Mathf.Sin(time * windSpeed) * windStrength;
        float currentDrag = Mathf.Lerp(lastDrag, drag, timeStacker);

        float talk = Mathf.Lerp(owner.lastTalking, owner.talking, timeStacker);
        float talkSine = 0.5f + 0.5f * Mathf.Sin(time / talkPulseSpeed);
        Color pulsedColor = Color.Lerp(dimNerveColor, brightNerveColor, talk * talkSine);

        float idleSine = 0.5f + 0.5f * Mathf.Sin(time * glowSpeed);
        float glow = Mathf.Lerp(Mathf.Lerp(idleGlowMin, idleGlowMax, idleSine), Mathf.Lerp(talkGlowMin, talkGlowMax, talkSine), talk);

        sLeaser.sprites[DistortionSprite].isVisible = distortionVisible;
        if (distortionVisible)
        {
            sLeaser.sprites[DistortionSprite].SetPosition(drawPos + new Vector2(0f, -cloakLength * 0.45f));
            sLeaser.sprites[DistortionSprite].alpha = distortionAlpha * FadeAlpha;
        }

        Vector2 headPos = drawPos + new Vector2(0f, headHeight);
        float headGlow = Mathf.Clamp01(glow * headGlowBoost);

        DrawLight(sLeaser.sprites[HeadGlowSprite], headPos, headGlowRad, pulsedColor, Mathf.Lerp(headGlowDimAlpha, headGlowBrightAlpha, headGlow) * FadeAlpha);

        sLeaser.sprites[HeadSprite].SetPosition(headPos);
        sLeaser.sprites[HeadSprite].color = Color.Lerp(pulsedColor, Color.white, headGlow * 0.3f);
        sLeaser.sprites[HeadSprite].alpha = FadeAlpha;

        TriangleMesh cloak = (TriangleMesh)sLeaser.sprites[CloakSprite];
        for (int row = 0; row <= cloakMeshRows; row++)
        {
            float progress = row / (float)cloakMeshRows;
            float rowWidth = Mathf.Lerp(cloakTopWidth, cloakBottomWidth, progress);
            float rowShift = WindShift(progress, wind, currentDrag);
            Color rowColor = Color.Lerp(topColor, bottomColor, progress);
            float rowAlpha = FadeAmount(progress) * FadeAlpha;

            for (int column = 0; column <= cloakMeshColumns; column++)
            {
                float side = column / (float)cloakMeshColumns * 2f - 1f;
                float edge = side * side;

                float x = side * rowWidth * 0.5f + rowShift;
                float y = -cloakLength * progress - edge * cloakTopRounding * (1f - progress) * (1f - progress) + edge * cloakBottomRounding * progress * progress;

                float brightness = Mathf.Lerp(1f, cloakEdgeDarkness, edge);

                cloak.MoveVertice(CloakVertex(row, column), drawPos + new Vector2(x, y));
                cloak.verticeColors[CloakVertex(row, column)] = new Color(rowColor.r * brightness, rowColor.g * brightness, rowColor.b * brightness, rowAlpha);
            }
        }

        Color lineColor = Color.Lerp(pulsedColor, Color.white, glow * nerveMaxLight);
        float lineAlpha = Mathf.Lerp(dimNerveAlpha, brightNerveAlpha, glow);
        float lightAlpha = Mathf.Lerp(dimLightAlpha, brightLightAlpha, glow);

        float glowScale = lightAlpha / lineAlpha;
        float lightScale = 1f + glow * lightGrow;

        for (int s = 0; s < spines.Count; s++)
        {
            Spine spine = spines[s];

            for (int p = 0; p < spine.points.Length; p++)
            {
                ref NervePoint point = ref spine.points[p];
                point.pos = drawPos + point.offset + new Vector2(WindShift(point.progress, wind, currentDrag), 0f);
                point.alpha = lineAlpha * FadeAmount(point.progress) * FadeAlpha;
            }

            DrawLongMesh((TriangleMesh)sLeaser.sprites[SpineSprite(s)], spine.points, false, nerveWidth, nerveWidth, lineColor);
            DrawGlowMesh((TriangleMesh)sLeaser.sprites[SpineGlowSprite(s)], spine.points, glowScale, spineGlowSize * lightScale, spineGlowSize * lightScale, pulsedColor);

            for (int b = 0; b < spineMaxBranches; b++)
            {
                bool exists = b < spine.branches.Count;
                sLeaser.sprites[BranchSprite(s, b)].isVisible = exists;
                sLeaser.sprites[BranchGlowSprite(s, b)].isVisible = exists;

                if (!exists) continue;

                Branch branch = spine.branches[b];
                NervePoint root = spine.points[branch.rootPoint];
                float branchFade = FadeAmount(root.progress) * FadeAlpha;

                for (int p = 0; p < branch.points.Length; p++)
                {
                    ref NervePoint point = ref branch.points[p];
                    point.pos = root.pos + point.offset;
                    point.alpha = lineAlpha * branchFade;
                }

                DrawLongMesh((TriangleMesh)sLeaser.sprites[BranchSprite(s, b)], branch.points, true, nerveWidth, nerveWidth * 0.5f, lineColor);
                DrawGlowMesh((TriangleMesh)sLeaser.sprites[BranchGlowSprite(s, b)], branch.points, glowScale, spineBranchGlowSize * lightScale, spineBranchGlowSize * lightScale, pulsedColor);
            }
        }
    }

    public struct NervePoint
    {
        public float progress;
        public Vector2 offset;
        public Vector2 pos;
        public float alpha;
    }

    public class Spine
    {
        public NervePoint[] points;
        public List<Branch> branches;

        public Spine(int index)
        {
            points = new NervePoint[spineSegments + 1];

            float[] segmentLengths = new float[spineSegments];
            float total = 0f;
            for (int i = 0; i < spineSegments; i++)
            {
                segmentLengths[i] = 1f + Random.Range(-spineSegmentDeviation, spineSegmentDeviation);
                total += segmentLengths[i];
            }

            float running = 0f;
            for (int i = 0; i <= spineSegments; i++)
            {
                if (i > 0)
                {
                    running += segmentLengths[i - 1];
                }

                float progress = running / total;
                float rowWidth = Mathf.Lerp(cloakTopWidth, cloakBottomWidth, progress);
                points[i].progress = progress;
                points[i].offset = new Vector2(SpineWave(index, i) * spineAmplitude * rowWidth, -cloakLength * progress);
            }

            branches = [];
            List<int> usedPoints = [];
            int count = Random.Range(spineMinBranches, spineMaxBranches + 1);

            for (int i = 0; i < count; i++)
            {
                int point = Mathf.RoundToInt(Random.Range(spineBranchMinAttach, spineBranchMaxAttach) * spineSegments);
                if (usedPoints.Contains(point) || usedPoints.Contains(point - 1) || usedPoints.Contains(point + 1)) continue;
                usedPoints.Add(point);

                float wave = SpineWave(index, point);
                float outward = Mathf.Abs(wave) > 0.15f ? Mathf.Sign(wave) : (Random.value < 0.5f ? -1f : 1f);

                branches.Add(new Branch(point, outward));
            }
        }
    }

    public class Branch
    {
        public int rootPoint;
        public NervePoint[] points;

        public Branch(int rootPoint, float outward)
        {
            this.rootPoint = rootPoint;
            points = new NervePoint[spineBranchSegments + 1];

            float bend = Random.Range(spineBranchMinBend, spineBranchMaxBend);
            float angle = Random.Range(spineBranchMinAngle, spineBranchMaxAngle);
            float stepLength = Random.Range(spineMinBranchLength, spineMaxBranchLength) / spineBranchSegments;

            for (int i = 1; i <= spineBranchSegments; i++)
            {
                angle = Mathf.Clamp(angle + Random.Range(-bend, bend), 0f, spineBranchAngleLimit);
                points[i].offset = points[i - 1].offset + new Vector2(outward * Mathf.Cos(angle * Mathf.Deg2Rad), -Mathf.Sin(angle * Mathf.Deg2Rad)) * stepLength;
            }
        }
    }
}