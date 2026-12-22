using ImGuiNET;
using Silk.NET.Core.Native;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Vulkan;
using Silk.NET.Windowing;
using System.Numerics;
using System.Reflection;

namespace GrafikaProjekt
{
    internal class Program
    {
        private static CameraDescriptor cameraDescriptor;

        private static GlObject skybox;

        // a jatekos auto: futar kisbusz
        private static GlObject deliveryCar;

        // az ut es a savokat elvalaszto csik, mindketto egy-egy kocka
        private static GlObject road;

        private static GlObject laneLine;

        // a fu: egy nagy, lapos zold kocka az ut alatt
        private static GlObject grass;

        // a hazak az ut ket oldalan: 3 fele epulet a Kenney City Kit-bol
        private static GlObject[] buildings;

        // egy sav szelessege es az ut hossza
        private const float LaneWidth = 3f;

        // az ut 1500 hosszu: egy kor (500) es meg amennyit elore latunk (1000)
        private const float RoadLength = 1500f;

        // egy kor hossza: ennyit kell menni, utana elolrol kezdjuk
        private const float RoundLength = 500f;

        // a kisbusz helye elore: minel kisebb (negativabb), annal messzebb jutott
        private static float carZ = 0f;

        // a kisbusz sebessege (egyseg / masodperc), fel/le nyillal valtozik
        private static float carSpeed = 20f;

        // a kisbusz savja: -1 = bal, 0 = kozepso, 1 = jobb
        private static int carLane = 0;

        // a kisbusz helye oldalra (x), savvaltaskor ez csuszik at a masik savba
        private static float carX = 0f;

        // milyen gyorsan csuszik at a masik savba (egyseg / masodperc)
        private const float LaneChangeSpeed = 15f;

        // ugras: a kisbusz magassaga (y) es a fuggoleges sebessege
        private static float carY = 0f;

        private static float carVerticalSpeed = 0f;

        // ekkora sebesseggel ugrik fel, es ennyivel huzza vissza a gravitacio
        private const float JumpSpeed = 12f;

        private const float Gravity = 30f;

        private static IWindow glWindow;

        private static GL Gl;

        private static IInputContext inputContext;

        private static ImGuiController controller = null;

        private const string ModelMatrixVariableName = "uModel";
        private const string NormalMatrixVariableName = "uNormal";
        private const string ViewMatrixVariableName = "uView";
        private const string ProjectionMatrixVariableName = "uProjection";

        private const string LightColorVariableName = "uLightColor";
        private const string LightPositionVariableName = "uLightPosition";
        private const string ViewPosVariableName = "uViewPos";

        private const string TextureVariableName = "uTexture";

        private static float LightIntensity = 1;

        private const string ShinenessVariableName = "uShininess";

        private static float Shininess = 50;

        private static uint program;

        static void Main(string[] args)
        {
            WindowOptions options = WindowOptions.Default;
            options.Title = "Grafika projekt";
            options.Size = new Silk.NET.Maths.Vector2D<int>(800, 800);

            glWindow = Window.Create(options);

            glWindow.Load += GlWindow_Load;
            glWindow.Update += GlWindow_Update;
            glWindow.Render += GlWindow_Render;
            glWindow.Closing += GlWindow_Closing;

            glWindow.Run();
        }

        /// <summary>
        /// Reads an embedded resource as string.
        /// </summary>
        /// <param name="resourceName"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private static string GetEmbeddedResourceString(string resourceName)
        {
            var resourceFullName = Assembly.GetExecutingAssembly().GetName().Name + "." + resourceName;

            using (var resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceFullName))
            using (StreamReader srResStream = new StreamReader(resStream))
            {
                var text = srResStream.ReadToEnd();
                return text;
            }
        }

        private static void Kp_KeyDown(IKeyboard keyboard, Key key, int arg3)
        {
            switch (key)
            {
                // C: kamera valtas (mogotte, vezeto szemevel, oldalrol)
                case Key.C:
                    cameraDescriptor.SwitchCamera();
                    break;
                // fel nyil: gyorsitas, de legfeljebb 40
                case Key.Up:
                    if (carSpeed < 40f)
                        carSpeed += 5f;
                    break;
                // le nyil: lassitas, de legalabb 10
                case Key.Down:
                    if (carSpeed > 10f)
                        carSpeed -= 5f;
                    break;
                // bal nyil: egy savval balra, ha meg nem a bal szelso savban van
                case Key.Left:
                    if (carLane > -1)
                        carLane--;
                    break;
                // jobb nyil: egy savval jobbra, ha meg nem a jobb szelso savban van
                case Key.Right:
                    if (carLane < 1)
                        carLane++;
                    break;
                // space: ugras, de csak ha a foldon van (a levegobol nem lehet ujra)
                case Key.Space:
                    if (carY == 0f)
                        carVerticalSpeed = JumpSpeed;
                    break;
            }
        }

        private static void GlWindow_Load()
        {
            cameraDescriptor = new CameraDescriptor();

            Gl = glWindow.CreateOpenGL();

            inputContext = glWindow.CreateInput();

            foreach (var kp in inputContext.Keyboards)
            {
                kp.KeyDown += Kp_KeyDown;
            }

            controller = new ImGuiController(Gl, glWindow, inputContext);

            skybox = GlObject.CreateSkyBox(Gl);

            // a futar kisbusz betoltese obj fajlbol, a Kenney texturaval (colormap.png)
            float[] deliveryCarColor = [1.0f, 0.5f, 0.1f, 1.0f];
            deliveryCar = ObjectResourceReader.CreateObjectFromResource(Gl, "delivery.obj", deliveryCarColor, "colormap.png");

            // az ut szurke, a csikok feherek
            float[] roadColor = [0.3f, 0.3f, 0.3f, 1.0f];
            road = GlObject.CreateCube(Gl, roadColor);

            float[] laneLineColor = [1.0f, 1.0f, 1.0f, 1.0f];
            laneLine = GlObject.CreateCube(Gl, laneLineColor);

            // a fu zold
            float[] grassColor = [0.4f, 0.75f, 0.35f, 1.0f];
            grass = GlObject.CreateCube(Gl, grassColor);

            // a hazak betoltese, a varosi csomag sajat texturajaval (city-colormap.png)
            float[] buildingColor = [0.8f, 0.8f, 0.8f, 1.0f];
            buildings = new GlObject[3];
            buildings[0] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-g.obj", buildingColor, "city-colormap.png");
            buildings[1] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-l.obj", buildingColor, "city-colormap.png");
            buildings[2] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-skyscraper-a.obj", buildingColor, "city-colormap.png");

            Gl.ClearColor(System.Drawing.Color.White);

            Gl.Enable(EnableCap.DepthTest);
            Gl.DepthFunc(DepthFunction.Lequal);

            SetUpGlProgramAndShaders();

            Gl.UseProgram(program);

            // Handle resizes
            glWindow.FramebufferResize += s =>
            {
                // Adjust the viewport to the new window size
                Gl.Viewport(s);
            };
        }

        private static void SetUpGlProgramAndShaders()
        {
            uint vshader = Gl.CreateShader(ShaderType.VertexShader);
            uint fshader = Gl.CreateShader(ShaderType.FragmentShader);

            Gl.Enable(EnableCap.CullFace);
            Gl.CullFace(TriangleFace.Back);

            var vertexShaderSource = GetEmbeddedResourceString("Shaders.VertexShader.vert");
            Gl.ShaderSource(vshader, vertexShaderSource);
            Gl.CompileShader(vshader);
            Gl.GetShader(vshader, ShaderParameterName.CompileStatus, out int vStatus);
            if (vStatus != (int)GLEnum.True)
                throw new Exception("Vertex shader failed to compile: " + Gl.GetShaderInfoLog(vshader));

            var fragmentShaderSource = GetEmbeddedResourceString("Shaders.FragmentShader.frag");
            Gl.ShaderSource(fshader, fragmentShaderSource);
            Gl.CompileShader(fshader);
            Gl.GetShader(fshader, ShaderParameterName.CompileStatus, out int fStatus);
            if (fStatus != (int)GLEnum.True)
                throw new Exception("Fragment shader failed to compile: " + Gl.GetShaderInfoLog(fshader));

            program = Gl.CreateProgram();
            Gl.AttachShader(program, vshader);
            Gl.AttachShader(program, fshader);
            Gl.LinkProgram(program);

            Gl.DetachShader(program, vshader);
            Gl.DetachShader(program, fshader);
            Gl.DeleteShader(vshader);
            Gl.DeleteShader(fshader);
            if ((ErrorCode)Gl.GetError() != ErrorCode.NoError)
            {
            }

            Gl.GetProgram(program, GLEnum.LinkStatus, out var status);
            if (status == 0)
            {
                Console.WriteLine($"Error linking shader {Gl.GetProgramInfoLog(program)}");
            }
        }

        private static void GlWindow_Update(double deltaTime)
        {
            controller.Update((float)deltaTime);

            // a kisbusz halad elore (-z fele): megtett ut = sebesseg * eltelt ido
            carZ -= carSpeed * (float)deltaTime;

            // ha elerte a kor veget, elolrol kezdi
            if (carZ < -RoundLength)
                carZ = 0f;

            // savvaltas: az x lassan atcsuszik a cel sav kozepere
            float targetX = carLane * LaneWidth;
            if (carX < targetX)
                carX = Math.Min(carX + LaneChangeSpeed * (float)deltaTime, targetX);
            else if (carX > targetX)
                carX = Math.Max(carX - LaneChangeSpeed * (float)deltaTime, targetX);

            // ugras: felfele megy, a gravitacio lassitja, aztan visszahuzza
            carVerticalSpeed -= Gravity * (float)deltaTime;
            carY += carVerticalSpeed * (float)deltaTime;

            // ha leert a foldre, ott marad
            if (carY < 0f)
            {
                carY = 0f;
                carVerticalSpeed = 0f;
            }

            // a kamera koveti a kisbuszt (az ugrast nem, hogy latszodjon)
            cameraDescriptor.CarPosition = new Vector3D<float>(carX, 0f, carZ);
        }

        private static unsafe void GlWindow_Render(double deltaTime)
        {
            Gl.Clear(ClearBufferMask.ColorBufferBit);
            Gl.Clear(ClearBufferMask.DepthBufferBit);

            SetViewMatrix();
            SetProjectionMatrix();

            SetLightColor(new Vector3(1, 1, 1) * LightIntensity);
            SetUniform1(Shininess, ShinenessVariableName);
            // a feny felulrol es hatulrol jon, igy az ut teteje is vilagos
            // a kisbusszal egyutt halad, kulonben egy ido utan nagyon hatulrol sutne
            SetLightPosition(new Vector3(0, 100, carZ + 100));
            SetViewPosition(new Vector3(cameraDescriptor.Position.X, cameraDescriptor.Position.Y, cameraDescriptor.Position.Z));

            // a fu az ut alatt
            DrawGrass();

            // az ut a 3 savval
            DrawRoad();

            // a hazak az ut ket oldalan
            DrawBuildings();

            // a kisbusz a sajat helyen (carX, carY, carZ), a sajat texturajaval
            // a vezeto szemevel nezetben (1) nem rajzoljuk, mert a kamera benne van
            if (cameraDescriptor.CameraMode != 1)
            {
                // a modell eleje a +z fele nez (a kamera fele), ezert 180 fokkal megforditjuk,
                // hogy elore, az ut fele (-z) nezzen
                var deliveryCarModelMatrix = Matrix4X4.CreateRotationY((float)Math.PI) * Matrix4X4.CreateTranslation(carX, carY, carZ);
                SetModelMatrix(deliveryCarModelMatrix);
                DrawWithTexture(deliveryCar);
            }

            // draw skybox
            DrawSkybox();

            // This is where you'll do all of your ImGUi rendering
            // Here, we're just showing the ImGui built-in demo window.
            //ImGuiNET.ImGui.ShowDemoWindow();
            ImGui.Begin("Beallitasok", ImGuiWindowFlags.AlwaysAutoResize);
            ImGui.SliderFloat("Fenyerosseg", ref LightIntensity, 0, 1);
            ImGui.SliderFloat("Shininess", ref Shininess, 0, 100);
            ImGui.Text("C: kamera valtas");
            ImGui.Text("Fel/Le nyil: gyorsitas, lassitas");
            ImGui.Text("Bal/Jobb nyil: savvaltas");
            ImGui.Text("Space: ugras");
            ImGui.Text("Sebesseg: " + carSpeed);
            ImGui.End();

            // Make sure ImGui renders too!
            controller.Render();
        }

        // texturas objektum rajzolasa: bekotjuk a kepet, es szolunk a shadernek
        private static unsafe void DrawWithTexture(GlObject glObject)
        {
            Gl.Uniform1(Gl.GetUniformLocation(program, "hasTexture"), 1);
            Gl.ActiveTexture(TextureUnit.Texture0);
            Gl.BindTexture(TextureTarget.Texture2D, glObject.texture.Value);

            glObject.Draw();

            Gl.BindTexture(TextureTarget.Texture2D, 0);
            Gl.Uniform1(Gl.GetUniformLocation(program, "hasTexture"), 0);
        }

        private static unsafe void DrawGrass()
        {
            // a kockat nagyon szelesre es laposra nyujtjuk, hogy a horizontig erjen
            var grassScale = Matrix4X4.CreateScale(2000f, 0.1f, 2000f);
            // a teteje y = -0.05-nel van, kicsit az ut alatt, igy az ut latszik rajta
            // a kisbusszal egyutt mozog, igy sosem erunk a szelere (egyszinu, ezert nem latszik)
            var grassTranslation = Matrix4X4.CreateTranslation(0f, -0.1f, carZ);
            SetModelMatrix(grassScale * grassTranslation);
            grass.Draw();
        }

        private static unsafe void DrawRoad()
        {
            // az ut: a kockat 3 sav szelesre, laposra es hosszura nyujtjuk
            // a teteje y = 0-nal van, ott allnak az autok
            var roadScale = Matrix4X4.CreateScale(3 * LaneWidth, 0.1f, RoadLength);
            // nagy resze elottunk van (-z fele), 50 egyseg a kamera mogott,
            // hogy oldalnezetben se lassuk a veget
            var roadTranslation = Matrix4X4.CreateTranslation(0f, -0.05f, -RoadLength / 2 + 50f);
            SetModelMatrix(roadScale * roadTranslation);
            road.Draw();

            // szaggatott csikok a savok kozott: 2 egyseg csik, utana 4 egyseg hely
            for (float z = 50f; z > -RoadLength + 50f; z -= 6f)
            {
                // bal csik: a bal es a kozepso sav kozott
                var leftLine = Matrix4X4.CreateScale(0.15f, 0.02f, 2f) * Matrix4X4.CreateTranslation(-LaneWidth / 2, 0.01f, z);
                SetModelMatrix(leftLine);
                laneLine.Draw();

                // jobb csik: a kozepso es a jobb sav kozott
                var rightLine = Matrix4X4.CreateScale(0.15f, 0.02f, 2f) * Matrix4X4.CreateTranslation(LaneWidth / 2, 0.01f, z);
                SetModelMatrix(rightLine);
                laneLine.Draw();
            }
        }

        private static unsafe void DrawBuildings()
        {
            // a hazak 5-szor nagyobbak, mint a modell, hogy illjenek a kisbuszhoz
            var buildingScale = Matrix4X4.CreateScale(5f, 5f, 5f);
            // a hazak bejarata a -z fele nez, ezert 90 fokkal elforgatjuk oket, hogy az ut fele nezzenek
            var leftRotation = Matrix4X4.CreateRotationY(-(float)Math.PI / 2);
            var rightRotation = Matrix4X4.CreateRotationY((float)Math.PI / 2);

            // 12 egysegenkent egy-egy haz mindket oldalon, az ut teljes hosszan
            int i = 0;
            for (float z = 50f; z > -RoadLength + 50f; z -= 12f)
            {
                // bal oldali haz, a 3 fele haz sorban valtakozik
                var leftBuilding = buildingScale * leftRotation * Matrix4X4.CreateTranslation(-18f, 0f, z);
                SetModelMatrix(leftBuilding);
                DrawWithTexture(buildings[i % 3]);

                // jobb oldali haz, eggyel elcsusztatva, hogy ne ugyanaz alljon szemben
                var rightBuilding = buildingScale * rightRotation * Matrix4X4.CreateTranslation(18f, 0f, z);
                SetModelMatrix(rightBuilding);
                DrawWithTexture(buildings[(i + 1) % 3]);

                i++;
            }
        }

        private static unsafe void DrawSkybox()
        {
            Gl.Uniform1(Gl.GetUniformLocation(program, "isSkybox"), 1);
            var skyboxModelMatrix = Matrix4X4.CreateTranslation(cameraDescriptor.Position);
            SetModelMatrix(skyboxModelMatrix);
            int textureLocation = Gl.GetUniformLocation(program, TextureVariableName);
            if (textureLocation == -1)
                throw new Exception($"{TextureVariableName} uniform not found.");
            Gl.Uniform1(textureLocation, 0);
            Gl.ActiveTexture(TextureUnit.Texture0);
            Gl.BindTexture(TextureTarget.Texture2D, skybox.texture.Value);
            skybox.Draw();
            Gl.Uniform1(Gl.GetUniformLocation(program, "isSkybox"), 0);
        }

        private static unsafe void SetLightColor(Vector3 lightColor)
        {
            SetUniform3(lightColor, LightColorVariableName);
        }

        private static unsafe void SetLightPosition(Vector3 lightPosition)
        {
            SetUniform3(lightPosition, LightPositionVariableName);
        }

        private static unsafe void SetViewPosition(Vector3 viewPosition)
        {
            SetUniform3(viewPosition, ViewPosVariableName);
        }

        private static unsafe void SetUniform3(Vector3 lightColor, string variabelName)
        {
            int location = Gl.GetUniformLocation(program, variabelName);

            if (location == -1)
            {
                throw new Exception($"{LightColorVariableName} uniform not found on shader.");
            }

            Gl.Uniform3(location, lightColor);
            CheckError();
        }

        private static unsafe void SetUniform1(float value, string variabelName)
        {
            int location = Gl.GetUniformLocation(program, variabelName);

            if (location == -1)
            {
                throw new Exception($"{LightColorVariableName} uniform not found on shader.");
            }

            Gl.Uniform1(location, value);
            CheckError();
        }

        private static unsafe void SetModelMatrix(Matrix4X4<float> modelMatrix)
        {
            // set model matrix
            int location = Gl.GetUniformLocation(program, ModelMatrixVariableName);

            if (location == -1)
            {
                throw new Exception($"{ModelMatrixVariableName} uniform not found on shader.");
            }

            Gl.UniformMatrix4(location, 1, false, (float*)&modelMatrix);
            CheckError();

            // set normal matrix
            var modelMatrixWithoutTranslation = new Matrix4X4<float>(modelMatrix.Row1, modelMatrix.Row2, modelMatrix.Row3, modelMatrix.Row4);
            modelMatrixWithoutTranslation.M41 = 0;
            modelMatrixWithoutTranslation.M42 = 0;
            modelMatrixWithoutTranslation.M43 = 0;
            modelMatrixWithoutTranslation.M44 = 1;
            Matrix4X4<float> modelInvers;
            Matrix4X4.Invert<float>(modelMatrixWithoutTranslation, out modelInvers);
            Matrix3X3<float> normalMatrix = new Matrix3X3<float>(Matrix4X4.Transpose(modelInvers));


            location = Gl.GetUniformLocation(program, NormalMatrixVariableName);

            if (location == -1)
            {
                throw new Exception($"{NormalMatrixVariableName} uniform not found on shader.");
            }

            Gl.UniformMatrix3(location, 1, false, (float*)&normalMatrix);
            CheckError();

        }

        private static unsafe void SetViewMatrix()
        {
            var viewMatrix = Matrix4X4.CreateLookAt(cameraDescriptor.Position, cameraDescriptor.Target, cameraDescriptor.UpVector);
            int location = Gl.GetUniformLocation(program, ViewMatrixVariableName);

            if (location == -1)
            {
                throw new Exception($"{ViewMatrixVariableName} uniform not found on shader.");
            }

            Gl.UniformMatrix4(location, 1, false, (float*)&viewMatrix);
            CheckError();
        }

        private static unsafe void SetProjectionMatrix()
        {
            // 60 fokos latoszog, az ablak aranyaval, hogy ne nyuljon szet a kep
            float aspectRatio = (float)glWindow.Size.X / glWindow.Size.Y;
            // 1000 egysegig latunk el, hogy az ut es a fu is a horizontig erjen
            var projectionMatrix = Matrix4X4.CreatePerspectiveFieldOfView<float>((float)(Math.PI / 3), aspectRatio, 0.1f, 1000);
            int location = Gl.GetUniformLocation(program, ProjectionMatrixVariableName);

            if (location == -1)
            {
                throw new Exception($"{ProjectionMatrixVariableName} uniform not found on shader.");
            }

            Gl.UniformMatrix4(location, 1, false, (float*)&projectionMatrix);
            CheckError();
        }

        public static void CheckError()
        {
            var error = (Silk.NET.OpenGL.ErrorCode)Gl.GetError();
            if (error != ErrorCode.NoError)
                throw new Exception("GL.GetError() returned " + error.ToString());
        }

        private static void GlWindow_Closing()
        {
            skybox.Dispose();
            deliveryCar.Dispose();
            road.Dispose();
            laneLine.Dispose();
            grass.Dispose();
            foreach (var building in buildings)
                building.Dispose();
        }
    }
}
