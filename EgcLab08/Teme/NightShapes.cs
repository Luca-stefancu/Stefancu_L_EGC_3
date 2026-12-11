using OpenTK.Mathematics;

namespace Egc;

public static class NightShapes
{
    /// Acoperișul: piramidă cu baza 1 × 1 în planul y = 0 și vârful în (0, 1, 0).
    /// Fiecare față are propriile 3 vârfuri, cu normala feței (muchii dure).
    public static Mesh Roof()
    {
        const float h = 0.5f;
        var apex = new Vector3(0.0f, 1.0f, 0.0f);
        Vector3 frontLeft = new(-h, 0.0f, h), frontRight = new(h, 0.0f, h);
        Vector3 backRight = new(h, 0.0f, -h), backLeft = new(-h, 0.0f, -h);

        var vertices = new float[12 * Mesh.FloatsPerVertex];
        var indices = new uint[12];

        AddTriangle(vertices, indices, 0, frontLeft, frontRight, apex);   // spre +Z
        AddTriangle(vertices, indices, 1, frontRight, backRight, apex);   // spre +X
        AddTriangle(vertices, indices, 2, backRight, backLeft, apex);     // spre -Z
        AddTriangle(vertices, indices, 3, backLeft, frontLeft, apex);     // spre -X

        return new Mesh(vertices, indices);
    }

    private static void AddTriangle(float[] vertices, uint[] indices, int face, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).Normalized();
        int first = 3 * face;
        SetVertex(vertices, first, a, 0.0f, 0.0f, normal);
        SetVertex(vertices, first + 1, b, 1.0f, 0.0f, normal);
        SetVertex(vertices, first + 2, c, 0.5f, 1.0f, normal);
        indices[first] = (uint)first;
        indices[first + 1] = (uint)first + 1;
        indices[first + 2] = (uint)first + 2;
    }

    private static void SetVertex(float[] vertices, int index, Vector3 p, float u, float v, Vector3 n)
    {
        int i = index * Mesh.FloatsPerVertex;
        vertices[i] = p.X;
        vertices[i + 1] = p.Y;
        vertices[i + 2] = p.Z;
        vertices[i + 3] = 1.0f;
        vertices[i + 4] = 1.0f;
        vertices[i + 5] = 1.0f;
        vertices[i + 6] = u;
        vertices[i + 7] = v;
        vertices[i + 8] = n.X;
        vertices[i + 9] = n.Y;
        vertices[i + 10] = n.Z;
    }
}