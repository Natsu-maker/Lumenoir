using Android.Opengl;
using Java.Nio;

namespace Lumenoir.Engine;

/// <summary>
/// Minimal 2D renderer using OpenGL ES 2.0 (available on all Android devices).
/// </summary>
public class Renderer
{
    private int _program;
    private int _locPos;
    private int _locSize;
    private int _locColor;
    private int _locScreen;
    private FloatBuffer? _vertexBuffer;

    public int Width { get; private set; }
    public int Height { get; private set; }

    public Renderer(int width, int height)
    {
        Width = width;
        Height = height;
        Init();
    }

    public void Resize(int width, int height)
    {
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
        GLES20.GlViewport(0, 0, Width, Height);
    }

    public void Clear(Color color)
    {
        GLES20.GlClearColor(color.R, color.G, color.B, color.A);
        GLES20.GlClear(GLES20.GlColorBufferBit);
    }

    public void DrawRect(Vec2 position, Vec2 size, Color color)
    {
        GLES20.GlUseProgram(_program);
        GLES20.GlUniform2f(_locPos, position.X, position.Y);
        GLES20.GlUniform2f(_locSize, size.X, size.Y);
        GLES20.GlUniform4f(_locColor, color.R, color.G, color.B, color.A);
        GLES20.GlUniform2f(_locScreen, Width, Height);

        GLES20.GlEnableVertexAttribArray(0);
        GLES20.GlVertexAttribPointer(0, 2, GLES20.GlFloat, false, 2 * 4, _vertexBuffer);
        GLES20.GlDrawArrays(GLES20.GlTriangleStrip, 0, 4);
        GLES20.GlDisableVertexAttribArray(0);
    }

    private void Init()
    {
        const string vs = @"
attribute vec2 aVert;
uniform vec2 uPos;
uniform vec2 uSize;
uniform vec2 uScreen;
void main() {
    vec2 px = uPos + aVert * uSize;
    vec2 ndc = vec2((px.x / uScreen.x) * 2.0 - 1.0,
                    1.0 - (px.y / uScreen.y) * 2.0);
    gl_Position = vec4(ndc, 0.0, 1.0);
}";

        const string fs = @"
precision mediump float;
uniform vec4 uColor;
void main() { gl_FragColor = uColor; }";

        int v = CompileShader(GLES20.GlVertexShader, vs);
        int f = CompileShader(GLES20.GlFragmentShader, fs);
        _program = GLES20.GlCreateProgram();
        GLES20.GlAttachShader(_program, v);
        GLES20.GlAttachShader(_program, f);
        GLES20.GlBindAttribLocation(_program, 0, "aVert");
        GLES20.GlLinkProgram(_program);

        int[] link = new int[1];
        GLES20.GlGetProgramiv(_program, GLES20.GlLinkStatus, link, 0);
        if (link[0] == 0)
            throw new Exception("Shader link failed: " + GLES20.GlGetProgramInfoLog(_program));

        GLES20.GlDeleteShader(v);
        GLES20.GlDeleteShader(f);

        _locPos = GLES20.GlGetUniformLocation(_program, "uPos");
        _locSize = GLES20.GlGetUniformLocation(_program, "uSize");
        _locColor = GLES20.GlGetUniformLocation(_program, "uColor");
        _locScreen = GLES20.GlGetUniformLocation(_program, "uScreen");

        // unit quad: (0,0)(1,0)(0,1)(1,1)
        float[] verts = { 0, 0, 1, 0, 0, 1, 1, 1 };
        var bb = ByteBuffer.AllocateDirect(verts.Length * 4)!;
        bb.Order(ByteOrder.NativeOrder()!);
        _vertexBuffer = bb.AsFloatBuffer()!;
        _vertexBuffer.Put(verts);
        _vertexBuffer.Position(0);
    }

    private static int CompileShader(int type, string src)
    {
        int s = GLES20.GlCreateShader(type);
        GLES20.GlShaderSource(s, src);
        GLES20.GlCompileShader(s);
        int[] status = new int[1];
        GLES20.GlGetShaderiv(s, GLES20.GlCompileStatus, status, 0);
        if (status[0] == 0)
            throw new Exception($"Shader compile failed: " + GLES20.GlGetShaderInfoLog(s));
        return s;
    }
}
