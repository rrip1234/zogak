using System.Collections.Generic;
using UnityEngine;
using R3;

[RequireComponent(typeof(PolygonCollider2D))]
public class Sliceable : MonoBehaviour
{
    public Subject<Unit> Sliced = new();
    
    MeshRenderer meshRenderer;
    MeshFilter meshFilter;
    PolygonCollider2D poly;
    Color color;

    public void Awake()
    {
        EventBus.OnSlice().Subscribe(x =>
        {
            if(!IsOutside(x.PointA, x.PointB, x.KeepLeft))
            {
                Debug.Log("Slice");
                Sliced.OnNext(Unit.Default);
                ClipByLine(x.PointA, x.PointB, x.KeepLeft);
            }
        })
        .AddTo(this);

        poly = GetComponent<PolygonCollider2D>();
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        color = sr.color;

        GameObject meshObj = new GameObject("Mesh");
        meshObj.transform.SetParent(transform, false);

        meshFilter = meshObj.AddComponent<MeshFilter>();
        meshRenderer = meshObj.AddComponent<MeshRenderer>();

        // Material 복사 + 텍스처 명시적으로 할당
        Material mat = new Material(sr.material);
        mat.mainTexture = sr.sprite.texture;
        meshRenderer.material = mat;

        sr.enabled = false;

        SyncMesh();
    }

    public bool IsOutside(Vector2 pointA, Vector2 pointB, bool keepLeft = true)
    {
        PolygonCollider2D poly = GetComponent<PolygonCollider2D>();

        Vector2 localA = transform.InverseTransformPoint(pointA);
        Vector2 localB = transform.InverseTransformPoint(pointB);

        for (int i = 0; i < poly.pathCount; i++)
        {
            foreach(Vector2 point in poly.GetPath(i))
            {
                if(IsInside(point, localA, localB, !keepLeft))
                    return false;
            }
        }

        return true;
    }

    public void ClipByLine(Vector2 pointA, Vector2 pointB, bool keepLeft = true)
    {
        PolygonCollider2D poly = GetComponent<PolygonCollider2D>();

        // 월드 좌표 → 로컬 좌표로 변환
        Vector2 localA = transform.InverseTransformPoint(pointA);
        Vector2 localB = transform.InverseTransformPoint(pointB);

        for (int i = 0; i < poly.pathCount; i++)
        {
            Vector2[] path = poly.GetPath(i);
            Vector2[] clipped = SutherlandHodgmanClip(path, localA, localB, keepLeft);

            if (clipped.Length >= 3)
                poly.SetPath(i, clipped);
            else
            {
                poly.SetPath(i, new Vector2[0]); // 완전히 잘린 경우
                gameObject.SetActive(false);
            }
                
        }

        SyncMesh();
    }

    // ── Sutherland-Hodgman 알고리즘 ──────────────────────────
    private Vector2[] SutherlandHodgmanClip(Vector2[] polygon, Vector2 a, Vector2 b, bool keepLeft)
    {
        List<Vector2> output = new List<Vector2>(polygon);

        if(output.Count == 0) return output.ToArray();

        List<Vector2> input = new List<Vector2>(output);
        output.Clear();

        Vector2 edgeStart = input[input.Count - 1];

        foreach(Vector2 edgeEnd in input)
        {
            bool endInside   = IsInside(edgeEnd,   a, b, keepLeft);
            bool startInside = IsInside(edgeStart, a, b, keepLeft);

            if(endInside)
            {
                if(!startInside)
                    output.Add(Intersect(edgeStart, edgeEnd, a, b)); // 교점 추가
                
                output.Add(edgeEnd);
            }
            else if(startInside)
            {
                output.Add(Intersect(edgeStart, edgeEnd, a, b)); // 교점만 추가
            }

            edgeStart = edgeEnd;
        }

        return output.ToArray();
    }

    // 점이 직선의 왼쪽(또는 오른쪽)에 있는지 판단
    // Cross product의 부호로 판단
    private bool IsInside(Vector2 point, Vector2 a, Vector2 b, bool keepLeft)
    {
        float cross = (b.x - a.x) * (point.y - a.y) - (b.y - a.y) * (point.x - a.x);
        return keepLeft ? cross <= 0 : cross >= 0;
    }

    private Vector2 Intersect(Vector2 p1, Vector2 p2, Vector2 a, Vector2 b)
    {
        float A1 = p2.y - p1.y, B1 = p1.x - p2.x;
        float C1 = A1 * p1.x + B1 * p1.y;

        float A2 = b.y - a.y, B2 = a.x - b.x;
        float C2 = A2 * a.x + B2 * a.y;

        float det = A1 * B2 - A2 * B1;

        if(Mathf.Abs(det) < 0.0001f)
            return p1; // 평행한 경우

        return new Vector2(
            (B2 * C1 - B1 * C2) / det,
            (A1 * C2 - A2 * C1) / det
        );
    }

    public void SyncMesh()
    {
        Vector2[] points = poly.GetPath(0);
        if (points.Length < 3) return;

        Mesh mesh = new Mesh();

        // Vector2 → Vector3
        Vector3[] verts = new Vector3[points.Length];
        for (int i = 0; i < points.Length; i++)
            verts[i] = points[i];

        // Triangulate (Ear Clipping)
        int[] tris = Triangulate(points);

        // UV는 로컬 좌표 기반으로 생성
        Vector2[] uvs = new Vector2[points.Length];
        Bounds bounds = GetBounds(points);
        Color[] colors = new Color[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            uvs[i] = new Vector2(
                Mathf.InverseLerp(bounds.min.x, bounds.max.x, points[i].x),
                Mathf.InverseLerp(bounds.min.y, bounds.max.y, points[i].y)
            );
            colors[i] = color;
        }

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.RecalculateNormals();

        meshFilter.mesh = mesh;
    }

    Bounds GetBounds(Vector2[] points)
    {
        Vector2 min = points[0], max = points[0];
        foreach (var p in points)
        {
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        return new Bounds((min + max) / 2f, max - min);
    }

    int[] Triangulate(Vector2[] points)
    {
        int[] tris = new int[(points.Length - 2) * 3];
        for (int i = 0; i < points.Length - 2; i++)
        {
            tris[i * 3]     = 0;
            tris[i * 3 + 1] = i + 1;
            tris[i * 3 + 2] = i + 2;
        }
        return tris;
    }

    public float GetArea()
    {
        Vector2[] points = GetComponent<PolygonCollider2D>().GetPath(0);
        float area = 0f;

        for (int i = 0; i < points.Length; i++)
        {
            Vector2 current = points[i];
            Vector2 next    = points[(i + 1) % points.Length];
            area += current.x * next.y - next.x * current.y;
        }

        return Mathf.Abs(area) / 2f;
    }
}