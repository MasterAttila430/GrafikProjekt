using Silk.NET.OpenGL;
using StbImageSharp;

namespace GrafikaProjekt
{
    internal class GlObject : IDisposable
    {
        uint vao;

        uint vertices;

        uint colors;

        public uint? texture;

        uint indices;

        uint indexArrayLength;

        GL Gl;

        // kocka egy szinnel, ebbol keszul az ut es a csikok is
        public static unsafe GlObject CreateCube(GL Gl, float[] color)
        {
            // csucsonkent: pozicio (x, y, z) es normalis (nx, ny, nz)
            float[] vertexArray = new float[] {
                // teteje
                -0.5f, 0.5f, 0.5f, 0f, 1f, 0f,
                0.5f, 0.5f, 0.5f, 0f, 1f, 0f,
                0.5f, 0.5f, -0.5f, 0f, 1f, 0f,
                -0.5f, 0.5f, -0.5f, 0f, 1f, 0f,

                // eleje (+z)
                -0.5f, 0.5f, 0.5f, 0f, 0f, 1f,
                -0.5f, -0.5f, 0.5f, 0f, 0f, 1f,
                0.5f, -0.5f, 0.5f, 0f, 0f, 1f,
                0.5f, 0.5f, 0.5f, 0f, 0f, 1f,

                // bal oldala
                -0.5f, 0.5f, 0.5f, -1f, 0f, 0f,
                -0.5f, 0.5f, -0.5f, -1f, 0f, 0f,
                -0.5f, -0.5f, -0.5f, -1f, 0f, 0f,
                -0.5f, -0.5f, 0.5f, -1f, 0f, 0f,

                // alja
                -0.5f, -0.5f, 0.5f, 0f, -1f, 0f,
                0.5f, -0.5f, 0.5f,0f, -1f, 0f,
                0.5f, -0.5f, -0.5f,0f, -1f, 0f,
                -0.5f, -0.5f, -0.5f,0f, -1f, 0f,

                // hatulja (-z)
                0.5f, 0.5f, -0.5f, 0f, 0f, -1f,
                -0.5f, 0.5f, -0.5f,0f, 0f, -1f,
                -0.5f, -0.5f, -0.5f,0f, 0f, -1f,
                0.5f, -0.5f, -0.5f,0f, 0f, -1f,

                // jobb oldala
                0.5f, 0.5f, 0.5f, 1f, 0f, 0f,
                0.5f, 0.5f, -0.5f,1f, 0f, 0f,
                0.5f, -0.5f, -0.5f,1f, 0f, 0f,
                0.5f, -0.5f, 0.5f,1f, 0f, 0f
            };

            // mind a 24 csucs ugyanazt a szint kapja
            List<float> colorList = new List<float>();
            for (int i = 0; i < 24; i++)
                colorList.AddRange(color);
            float[] colorArray = colorList.ToArray();

            uint[] indexArray = new uint[] {
                0, 1, 2,
                0, 2, 3,

                4, 5, 6,
                4, 6, 7,

                8, 9, 10,
                10, 11, 8,

                12, 14, 13,
                12, 15, 14,

                17, 16, 19,
                17, 19, 18,

                20, 22, 21,
                20, 23, 22
            };
            return CreateGlObjectFromDescriptions(Gl, vertexArray, colorArray, indexArray);
        }

        public static unsafe GlObject CreateSkyBox(GL Gl)
        {
            // csucsonkent: pozicio (x, y, z), normalis (nx, ny, nz) es hely a kepen (u, v)
            // a normalisok befele mutatnak, mert a kockat belulrol nezzuk
            float[] vertexArray = new float[] {
                // teteje
                -0.5f, 0.5f, 0.5f, 0f, -1f, 0f, 1f/4f, 0f/4f,
                0.5f, 0.5f, 0.5f, 0f, -1f, 0f, 2f/4f, 0f/4f,
                0.5f, 0.5f, -0.5f, 0f, -1f, 0f, 2f/4f, 1f/3f,
                -0.5f, 0.5f, -0.5f, 0f, -1f, 0f, 1f/4f, 1f/3f,

                // +z oldala: mogottunk
                -0.5f, 0.5f, 0.5f, 0f, 0f, -1f, 1, 1f/3f,
                -0.5f, -0.5f, 0.5f, 0f, 0f, -1f, 4f/4f, 2f/3f,
                0.5f, -0.5f, 0.5f, 0f, 0f, -1f, 3f/4f, 2f/3f,
                0.5f, 0.5f, 0.5f, 0f, 0f, -1f,  3f/4f, 1f/3f,

                // bal oldala (-x)
                -0.5f, 0.5f, 0.5f, 1f, 0f, 0f, 0, 1f/3f,
                -0.5f, 0.5f, -0.5f, 1f, 0f, 0f,1f/4f, 1f/3f,
                -0.5f, -0.5f, -0.5f, 1f, 0f, 0f, 1f/4f, 2f/3f,
                -0.5f, -0.5f, 0.5f, 1f, 0f, 0f, 0f/4f, 2f/3f,

                // alja
                -0.5f, -0.5f, 0.5f, 0f, 1f, 0f, 1f/4f, 1f,
                0.5f, -0.5f, 0.5f,0f, 1f, 0f, 2f/4f, 1f,
                0.5f, -0.5f, -0.5f,0f, 1f, 0f, 2f/4f, 2f/3f,
                -0.5f, -0.5f, -0.5f,0f, 1f, 0f, 1f/4f, 2f/3f,

                // -z oldala: elottunk, erre megyunk
                 0.5f, 0.5f, -0.5f, 0f, 0f, 1f, 2f/4f, 1f/3f,
                -0.5f, 0.5f, -0.5f, 0f, 0f, 1f, 1f/4f, 1f/3f,
                -0.5f, -0.5f, -0.5f,0f, 0f, 1f, 1f/4f, 2f/3f,
                0.5f, -0.5f, -0.5f,0f, 0f, 1f, 2f/4f, 2f/3f,

                // jobb oldala (+x)
                 0.5f, 0.5f, 0.5f, -1f, 0f, 0f, 3f/4f, 1f/3f,
                0.5f, 0.5f, -0.5f,-1f, 0f, 0f, 2f/4f, 1f/3f,
                0.5f, -0.5f, -0.5f, -1f, 0f, 0f, 2f/4f, 2f/3f,
                0.5f, -0.5f, 0.5f, -1f, 0f, 0f, 3f/4f, 2f/3f,
            };

            // a szin itt nem szamit (a kepbol jon), de minden csucsnak kell egy, ezert fekete
            List<float> colorList = new List<float>();
            for (int i = 0; i < 24; i++)
                colorList.AddRange(new float[] { 0.0f, 0.0f, 0.0f, 1.0f });
            float[] colorArray = colorList.ToArray();

            uint[] indexArray = new uint[] {
                0, 2, 1,
                0, 3, 2,

                4, 6, 5,
                4, 7, 6,

                8, 10, 9,
                10, 8, 11,

                12, 13, 14,
                12, 14, 15,

                17, 19, 16,
                17, 18, 19,

                20, 21, 22,
                20, 22, 23
            };

            var skyboxImageResult = ReadTextureImage("skybox.png");

            return CreateGlObjectFromDescriptions(Gl, vertexArray, colorArray, indexArray, skyboxImageResult);
        }

        // kep beolvasasa a Resources mappabol (a skybox es az autok texturaja)
        internal static unsafe ImageResult ReadTextureImage(string textureName)
        {
            ImageResult result;

            using (Stream imageStream = typeof(GlObject).Assembly.GetManifestResourceStream("GrafikaProjekt.Resources." + textureName))
            {
                result = ImageResult.FromStream(imageStream, ColorComponents.RedGreenBlueAlpha);
            }

            return result;
        }

        // a csucsok, szinek, indexek (es ha van, a textura) feltoltese a GPU-ra, egy VAO-ba
        internal static unsafe GlObject CreateGlObjectFromDescriptions(GL Gl, float[] vertexArray, float[] colorArray, uint[] indexArray, ImageResult textureImage = null)
        {
            uint vao = Gl.GenVertexArray();
            Gl.BindVertexArray(vao);

            uint offsetPos = 0;
            uint offsetNormal = offsetPos + (3 * sizeof(float));
            uint offsetTexture = offsetNormal + (3 * sizeof(float));
            uint vertexSize = textureImage == null ? offsetTexture : offsetTexture + (2 * sizeof(float));

            // a csucsok bufferje: pozicio (0), normalis (2) es ha van textura, a hely a kepen (3)
            uint vertices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)vertexArray.AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, true, vertexSize, (void*)offsetNormal);
            Gl.EnableVertexAttribArray(2);

            if (textureImage != null)
            {
                Gl.VertexAttribPointer(3, 2, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetTexture);
                Gl.EnableVertexAttribArray(3);
            }

            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            // a szinek kulon bufferben vannak (1)
            uint colors = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)colorArray.AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 0, null);
            Gl.EnableVertexAttribArray(1);
            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            // az indexek: melyik 3 csucs alkot egy haromszoget
            uint indices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)indexArray.AsSpan(), GLEnum.StaticDraw);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
            Gl.BindVertexArray(0);

            uint? texture = null;
            if (textureImage != null)
            {
                // a textura letrehozasa es bekotese a 0. texturaegysegre
                texture = Gl.GenTexture();
                Gl.ActiveTexture(TextureUnit.Texture0);
                Gl.BindTexture(TextureTarget.Texture2D, texture.Value);

                // a kep atkuldese a GPU-ra

                var textureBytes = (ReadOnlySpan<byte>)(textureImage.Data.AsSpan());

                Gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba, (uint)textureImage.Width, (uint)textureImage.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, textureBytes);

                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
                // Linear: a kozeli kepek simabbak, nem pixelesek
                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
                Gl.BindTexture(TextureTarget.Texture2D, 0);
            }

            return new GlObject(Gl, vao, vertices, colors, texture, indices, (uint)indexArray.Length);
        }

        private GlObject(GL Gl, uint vao, uint vertices, uint colors, uint? texture, uint indices, uint indexArrayLength)
        {
            this.Gl = Gl;
            this.vao = vao;
            this.vertices = vertices;
            this.colors = colors;
            this.texture = texture;
            this.indices = indices;
            this.indexArrayLength = indexArrayLength;
        }

        // bezaraskor a GPU-n levo bufferek torlese
        public void Dispose()
        {
            Gl.DeleteBuffer(vertices);
            Gl.DeleteBuffer(colors);
            Gl.DeleteBuffer(indices);
            Gl.DeleteVertexArray(vao);
        }

        // rajzolas: a VAO es az indexek alapjan kirajzoljuk a haromszogeket
        internal unsafe void Draw()
        {
            Gl.BindVertexArray(vao);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.DrawElements(PrimitiveType.Triangles, indexArrayLength, DrawElementsType.UnsignedInt, null);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
            Gl.BindVertexArray(0);
        }
    }
}
