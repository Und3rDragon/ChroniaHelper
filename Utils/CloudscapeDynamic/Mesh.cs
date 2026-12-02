using Microsoft.Xna.Framework.Graphics;

namespace ChroniaHelper.Utils.CloudscapeDynamic;

/// <summary>
/// 管理一组顶点与索引，并把它们一次性画出来。
/// </summary>
/// <typeparam name="T">网格使用的顶点类型</typeparam>
public class Mesh<T> : IDisposable where T : struct, IVertexType
{
    private List<T> _vertices = new();
    private List<int> _indices = new();

    /// <summary>
    /// 顶点数组，Bake 之前为 null。
    /// </summary>
    public T[] Vertices { get; private set; }

    /// <summary>
    /// 索引数组，Bake 之前为 null。
    /// </summary>
    public int[] Indices { get; private set; }

    /// <summary>
    /// 当前顶点数量。
    /// </summary>
    public int VertexCount => Baked ? Vertices.Length : _vertices.Count;

    /// <summary>
    /// 当前三角形数量，即索引数除以 3。
    /// </summary>
    public int Triangles { get; private set; }

    /// <summary>
    /// 网格是否已经 Bake。
    /// </summary>
    public bool Baked { get; private set; }

    /// <summary>
    /// 添加单个顶点，只能在 Bake 之前调用。
    /// </summary>
    public void AddVertex(T vertex)
    {
        if (Baked)
            throw new InvalidOperationException("Cannot add a vertex to a baked mesh!");

        _vertices.Add(vertex);
    }

    /// <summary>
    /// 添加一批顶点，只能在 Bake 之前调用。
    /// </summary>
    public void AddVertices(params T[] vertices)
    {
        if (Baked)
            throw new InvalidOperationException("Cannot add vertices to a baked mesh!");

        _vertices.AddRange(vertices);
    }

    /// <summary>
    /// 按三个顶点索引添加一个三角形，只能在 Bake 之前调用。
    /// </summary>
    public void AddTriangle(int a, int b, int c)
    {
        if (Baked)
            throw new InvalidOperationException("Cannot add indices to a baked mesh!");

        _indices.Add(a);
        _indices.Add(b);
        _indices.Add(c);

        ++Triangles;
    }

    /// <summary>
    /// 生成绘制用的顶点与索引数组，只能调用一次，之后网格不可再编辑。
    /// </summary>
    public void Bake()
    {
        if (Baked)
            throw new InvalidOperationException("Cannot bake mesh that was already baked!");

        Vertices = _vertices.ToArray();
        Indices = _indices.ToArray();

        Baked = true;
    }

    /// <summary>
    /// 绘制网格，只能在 Bake 之后调用。
    /// </summary>
    public void Draw()
    {
        if (!Baked)
            throw new InvalidOperationException("A mesh must be baked in order for its vertices to be drawn!");

        if (VertexCount == 0)
            return;

        Engine.Graphics.GraphicsDevice.DrawUserIndexedPrimitives
        (
            PrimitiveType.TriangleList,
            Vertices, 0, VertexCount,
            Indices, 0, Triangles
        );
    }

    public void Dispose()
    {
        _vertices = null;
        Vertices = null;
        _indices = null;
        Indices = null;
    }
}
