using ImGuiNET;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Windowing;
using System.Numerics;
using System.Reflection;

namespace GrafikaProjekt
{
    internal class Program
    {
        // a jatekos auto: futar kisbusz
        private static GlObject deliveryCar;

        // az ut es a savokat elvalaszto csik, mindketto egy-egy kocka
        private static GlObject road;

        private static GlObject laneLine;

        // a fu: egy nagy, lapos zold kocka az ut alatt
        private static GlObject grass;

        // a hazak az ut ket oldalan: 6 fele epulet a Kenney City Kit-bol
        private static GlObject[] buildings;

        // fa az ut es a hazak kozott (Kenney City Kit Suburban)
        private static GlObject tree;

        // a szembejovo autok modelljei: sedan, taxi, suv, rendor traktor
        private static GlObject[] carModels;

        // az egbolt: egy kocka, belulrol a skybox kepevel
        private static GlObject skybox;

        // egy sav szelessege
        private const float LaneWidth = 3f;

        // az ut 1500 hosszu: amennyit bejarunk (504) es meg amennyit elore latunk (1000)
        private const float RoadLength = 1500f;

        // ennyi ut utan a kisbusz visszaugrik az ut elejere, az autokkal egyutt
        // 504 = 7 * 72, es a hazak (6 fele haz * 12 = 72) es a csikok (6) is ennyi utan
        // ismetlodnek, ezert az ugras nem latszik
        private const float RoadLoopLength = 504f;

        // a kisbusz helye elore: minel kisebb (negativabb), annal messzebb jutott
        private static float carZ = 0f;

        // a kisbusz sebessege (egyseg / masodperc): nem lehet valtoztatni, koronkent no
        private static float carSpeed = 40f;

        // a kisbusz savja: -1 = bal, 0 = kozepso, 1 = jobb
        private static int carLane = 0;

        // a kisbusz helye oldalra (x), savvaltaskor ez csuszik at a masik savba
        private static float carX = 0f;

        // milyen gyorsan csuszik at a masik savba (egyseg / masodperc)
        private const float LaneChangeSpeed = 20f;

        // ugras: a kisbusz magassaga (y) es a fuggoleges sebessege
        private static float carY = 0f;

        private static float carVerticalSpeed = 0f;

        // ekkora sebesseggel ugrik fel, es ennyivel huzza vissza a gravitacio
        private const float JumpSpeed = 12f;

        private const float Gravity = 30f;

        // a szembejovo autok: mindig ugyanennyi van, az elhaladtak ujra elore kerulnek
        private static List<OncomingCar> oncomingCars = new List<OncomingCar>();

        private const int OncomingCarCount = 14;

        // a szembejovo autok ennyivel gyorsabbak minden uj korben
        private const float OncomingSpeedUpPerRound = 6f;

        // veletlenszamok a szembejovo autokhoz (modell, sav, sebesseg, tavolsag)
        private static Random random = new Random();

        // a jatekos eletei, minden utkozes elvesz egyet
        private static int lives = 3;

        // pontszam: +1 minden kikerult autoert, +10 minden kor vegen
        private static int score = 0;

        // hanyadik korben jarunk (1-3)
        private static int round = 1;

        // koronkent ennyi autot kell kikerulni: az 1. korben 15, a 2.-ban 20, a 3.-ban 30
        private static int[] carsToPassPerRound = { 15, 20, 30 };

        // a kisbusz sebessege koronkent: 40, 50, 60
        private static float[] speedPerRound = { 40f, 50f, 60f };

        // ebben a korben eddig kikerult autok
        private static int passedCars = 0;

        // igaz, ha elfogyott az elet (vesztettunk): ilyenkor all a jatek, R gombbal ujraindul
        private static bool gameOver = false;

        // igaz, ha mind a 3 kort teljesitettuk (nyertunk)
        private static bool gameWon = false;

        // a kamera: ket nezet, a C gombbal valtunk kozottuk
        private static CameraDescriptor cameraDescriptor;

        // az ablak, az OpenGL, a billentyuzet es az ImGui (a szeminariumbol)
        private static IWindow glWindow;

        private static GL Gl;

        private static IInputContext inputContext;

        private static ImGuiController controller = null;

        // a shader program es a benne levo valtozok (uniformok) nevei
        private static uint program;

        private const string ModelMatrixVariableName = "uModel";
        private const string NormalMatrixVariableName = "uNormal";
        private const string ViewMatrixVariableName = "uView";
        private const string ProjectionMatrixVariableName = "uProjection";

        private const string LightColorVariableName = "uLightColor";
        private const string LightPositionVariableName = "uLightPosition";
        private const string ViewPosVariableName = "uViewPos";

        private const string TextureVariableName = "uTexture";

        private const string ShinenessVariableName = "uShininess";

        // a csillogas erossege: minel nagyobb, annal kisebb es elesebb a fenyes folt
        private const float Shininess = 50f;

        static void Main(string[] args)
        {
            WindowOptions options = WindowOptions.Default;
            options.Title = "Sietos Futar";
            options.Size = new Silk.NET.Maths.Vector2D<int>(800, 800);

            glWindow = Window.Create(options);

            // az ablak esemenyei: betoltes, frissites (mozgas), rajzolas, bezaras
            glWindow.Load += GlWindow_Load;
            glWindow.Update += GlWindow_Update;
            glWindow.Render += GlWindow_Render;
            glWindow.Closing += GlWindow_Closing;

            glWindow.Run();
        }

        private static void GlWindow_Load()
        {
            cameraDescriptor = new CameraDescriptor();

            Gl = glWindow.CreateOpenGL();

            // a billentyuzet: gomb lenyomasakor a Kp_KeyDown fut le
            inputContext = glWindow.CreateInput();
            foreach (var kp in inputContext.Keyboards)
            {
                kp.KeyDown += Kp_KeyDown;
            }

            controller = new ImGuiController(Gl, glWindow, inputContext);

            // ketszer nagyobb betuk az ImGui ablakokban
            ImGui.GetIO().FontGlobalScale = 2f;

            skybox = GlObject.CreateSkyBox(Gl);

            // a texturas modellek szine nem szamit (a szin a texturabol jon),
            // ezert mindegyik ugyanazt a feher szint kapja
            float[] textureModelColor = [1.0f, 1.0f, 1.0f, 1.0f];

            // a futar kisbusz betoltese obj fajlbol, a Kenney texturaval (colormap.png)
            deliveryCar = ObjectResourceReader.CreateObjectFromResource(Gl, "delivery.obj", textureModelColor, "colormap.png");

            // az ut szurke, a csikok feherek
            float[] roadColor = [0.3f, 0.3f, 0.3f, 1.0f];
            road = GlObject.CreateCube(Gl, roadColor);

            float[] laneLineColor = [1.0f, 1.0f, 1.0f, 1.0f];
            laneLine = GlObject.CreateCube(Gl, laneLineColor);

            // a fu zold
            float[] grassColor = [0.4f, 0.75f, 0.35f, 1.0f];
            grass = GlObject.CreateCube(Gl, grassColor);

            // a hazak betoltese, a varosi csomag sajat texturajaval (city-colormap.png)
            buildings = new GlObject[6];
            buildings[0] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-a.obj", textureModelColor, "city-colormap.png");
            buildings[1] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-g.obj", textureModelColor, "city-colormap.png");
            buildings[2] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-skyscraper-a.obj", textureModelColor, "city-colormap.png");
            buildings[3] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-i.obj", textureModelColor, "city-colormap.png");
            buildings[4] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-l.obj", textureModelColor, "city-colormap.png");
            buildings[5] = ObjectResourceReader.CreateObjectFromResource(Gl, "building-skyscraper-c.obj", textureModelColor, "city-colormap.png");

            // a fa, a kertvarosi csomag sajat texturajaval (suburban-colormap.png)
            tree = ObjectResourceReader.CreateObjectFromResource(Gl, "tree-large.obj", textureModelColor, "suburban-colormap.png");

            // a szembejovo autok modelljei, ugyanazzal a texturaval, mint a kisbusz
            carModels = new GlObject[4];
            carModels[0] = ObjectResourceReader.CreateObjectFromResource(Gl, "sedan.obj", textureModelColor, "colormap.png");
            carModels[1] = ObjectResourceReader.CreateObjectFromResource(Gl, "taxi.obj", textureModelColor, "colormap.png");
            carModels[2] = ObjectResourceReader.CreateObjectFromResource(Gl, "suv.obj", textureModelColor, "colormap.png");
            carModels[3] = ObjectResourceReader.CreateObjectFromResource(Gl, "tractor-police.obj", textureModelColor, "colormap.png");

            // a jatek inditasa: kezdoertekek es a szembejovo autok
            StartGame();

            // hatterszin (a skybox ugyis eltakarja)
            Gl.ClearColor(System.Drawing.Color.White);

            // melysegteszt: a kozelebbi objektum eltakarja a tavolabbit
            Gl.Enable(EnableCap.DepthTest);
            Gl.DepthFunc(DepthFunction.Lequal);

            SetUpGlProgramAndShaders();

            Gl.UseProgram(program);

            // ha atmeretezzuk az ablakot, a rajzolasi terulet is valtozzon vele
            glWindow.FramebufferResize += s =>
            {
                Gl.Viewport(s);
            };
        }

        // uj jatek: minden a kezdoertekre all, es letrehozzuk a szembejovo autokat
        // (a jatek elejen, es Game Over utan az R gombra)
        private static void StartGame()
        {
            score = 0;
            lives = 3;
            round = 1;
            passedCars = 0;
            gameOver = false;
            gameWon = false;

            carZ = 0f;
            carX = 0f;
            carY = 0f;
            carLane = 0;
            carSpeed = speedPerRound[0];
            carVerticalSpeed = 0f;

            // a szembejovo autok letrehozasa, mindegyik a kisbusz ele kerul
            oncomingCars.Clear();
            for (int i = 0; i < OncomingCarCount; i++)
            {
                var car = new OncomingCar();
                PlaceCarAhead(car);
                oncomingCars.Add(car);
            }
        }

        private static void Kp_KeyDown(IKeyboard keyboard, Key key, int arg3)
        {
            switch (key)
            {
                // C: kamera valtas (mogotte vagy a vezeto szemevel)
                case Key.C:
                    cameraDescriptor.SwitchCamera();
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
                // R: uj jatek, de csak ha vege volt (vesztettunk vagy nyertunk)
                case Key.R:
                    if (gameOver || gameWon)
                        StartGame();
                    break;
            }
        }

        private static void GlWindow_Update(double deltaTime)
        {
            controller.Update((float)deltaTime);

            // ha vege a jateknak (vesztettunk vagy nyertunk), minden all, amig R-t nem nyomunk
            if (gameOver || gameWon)
                return;

            // a kisbusz mozgatasa: elore, savvaltas, ugras
            MoveDeliveryCar((float)deltaTime);

            // a szembejovo autok mozgatasa
            MoveOncomingCars((float)deltaTime);

            // ha egy szembejovo auto utoleri az elotte haladot, lelassit
            SlowDownBehindCars();

            // utkozes a szembejovo autokkal
            CheckCollisions();

            // ha kikerultuk az ebben a korben szukseges autokat, vege a kornek
            CheckRoundEnd();

            // ha a kisbusz az ut vegere ert, pontosan 504-gyel visszaugrik az elejere,
            // az autok is vele ugranak, igy ugyanolyan messze maradnak tolunk
            if (carZ < -RoadLoopLength)
            {
                carZ += RoadLoopLength;
                foreach (var car in oncomingCars)
                    car.Z += RoadLoopLength;
            }

            // a kamera koveti a kisbuszt; az ugrast csak a vezeto szemevel nezetben (1) koveti,
            // a mogotte nezetben nem, hogy kivulrol latszodjon, ahogy a kisbusz felugrik
            float cameraY = 0f;
            if (cameraDescriptor.CameraMode == 1)
                cameraY = carY;
            cameraDescriptor.CarPosition = new Vector3D<float>(carX, cameraY, carZ);
        }

        private static void MoveDeliveryCar(float deltaTime)
        {
            // a kisbusz halad elore (-z fele): megtett ut = sebesseg * eltelt ido
            carZ -= carSpeed * deltaTime;

            // savvaltas: az x lassan atcsuszik a cel sav kozepere
            float targetX = carLane * LaneWidth;
            if (carX < targetX)
                carX = Math.Min(carX + LaneChangeSpeed * deltaTime, targetX);
            else if (carX > targetX)
                carX = Math.Max(carX - LaneChangeSpeed * deltaTime, targetX);

            // ugras: felfele megy, a gravitacio lassitja, aztan visszahuzza
            carVerticalSpeed -= Gravity * deltaTime;
            carY += carVerticalSpeed * deltaTime;

            // ha leert a foldre, ott marad
            if (carY < 0f)
            {
                carY = 0f;
                carVerticalSpeed = 0f;
            }
        }

        private static void MoveOncomingCars(float deltaTime)
        {
            foreach (var car in oncomingCars)
            {
                // felenk jon (+z fele)
                car.Z += car.Speed * deltaTime;

                // ha mar elhaladt mogottunk, kikerultuk: +1 pont, es ujra elore kerul
                if (car.Z > carZ + 20f)
                {
                    score++;
                    passedCars++;
                    PlaceCarAhead(car);
                }
            }
        }

        // az autot elore rakja: veletlen modell, sav es sebesseg
        private static void PlaceCarAhead(OncomingCar car)
        {
            // random.Next(a, b): egesz szam a-tol b-1-ig
            car.ModelIndex = random.Next(0, 4);
            car.Lane = random.Next(-1, 2);

            // veletlen sebesseg 14-23 kozott, es minden uj korben gyorsabbak
            car.Speed = random.Next(14, 24) + (round - 1) * OncomingSpeedUpPerRound;

            // a legtavolabbi auto moge kerul, 10-29 egyseggel, igy nem lesz egymason ket auto
            // (de legalabb 200 egyseggel elottunk, hogy messze tunjon fel)
            float farthestZ = carZ - 200f;
            foreach (var other in oncomingCars)
            {
                if (other.Z < farthestZ)
                    farthestZ = other.Z;
            }
            car.Z = farthestZ - 10f - random.Next(0, 20);
        }

        // ha egy auto a sajat savjaban utoleri az elotte halado autot, lelassit
        // annak a sebessegere, igy nem utkoznek ossze (ez a szembejovo autok egymas kozti interakcioja)
        private static void SlowDownBehindCars()
        {
            foreach (var car in oncomingCars)
            {
                foreach (var other in oncomingCars)
                {
                    // az other ugyanabban a savban halad, elotte van (nagyobb a z-je, kozelebb hozzank),
                    // es 8 egysegnel kozelebb er hozza
                    if (other != car && other.Lane == car.Lane && other.Z > car.Z && other.Z - car.Z < 8f)
                    {
                        // ha gyorsabb, mint az elotte halado, lelassit ugyanakkorara
                        if (car.Speed > other.Speed)
                            car.Speed = other.Speed;
                    }
                }
            }
        }

        private static void CheckRoundEnd()
        {
            if (passedCars >= carsToPassPerRound[round - 1])
            {
                // kor vege: +10 pont
                score += 10;

                if (round == 3)
                {
                    // a 3. kor utan nyertunk
                    gameWon = true;
                }
                else
                {
                    // kovetkezo kor: ujra 0-rol szamoljuk a kikerult autokat,
                    // a kisbusz az uj kor sebessegevel megy, a szembejovo autok is gyorsabbak
                    round++;
                    passedCars = 0;
                    carSpeed = speedPerRound[round - 1];
                    foreach (var car in oncomingCars)
                        car.Speed += OncomingSpeedUpPerRound;
                }
            }
        }

        private static void CheckCollisions()
        {
            foreach (var car in oncomingCars)
            {
                // milyen messze van az auto oldalra (x) es elore (z)
                float distanceX = Math.Abs(carX - car.Lane * LaneWidth);
                float distanceZ = Math.Abs(carZ - car.Z);

                // osszeernek, ha oldalra 1.5-nel (ket fel szelesseg) es elore 3-nal (ket fel hossz)
                // kozelebb vannak, es a kisbusz nem ugrott at az auto felett (az auto kb. 1.5 magas)
                if (distanceX < 1.5f && distanceZ < 3f && carY < 1.5f)
                {
                    lives--;
                    // az eltalalt auto eltunik: ujra elore kerul
                    PlaceCarAhead(car);

                    // ha elfogyott az elet, vege a jateknak
                    if (lives == 0)
                        gameOver = true;

                    // egy kepkockaban csak egy utkozes szamit
                    break;
                }
            }
        }

        private static unsafe void GlWindow_Render(double deltaTime)
        {
            Gl.Clear(ClearBufferMask.ColorBufferBit);
            Gl.Clear(ClearBufferMask.DepthBufferBit);

            SetViewMatrix();
            SetProjectionMatrix();

            // feher feny, a csillogas erossegevel
            SetLightColor(new Vector3(1, 1, 1));
            SetUniform1(Shininess, ShinenessVariableName);
            // a feny felulrol es hatulrol jon, igy az ut teteje is vilagos
            // a kisbusszal egyutt halad, kulonben egy ido utan nagyon hatulrol sutne
            SetLightPosition(new Vector3(0, 100, carZ + 100));
            SetViewPosition(new Vector3(cameraDescriptor.Position.X, cameraDescriptor.Position.Y, cameraDescriptor.Position.Z));

            // a fu az ut alatt
            DrawGrass();

            // az ut a 3 savval
            DrawRoad();

            // a hazak es a fak az ut ket oldalan
            DrawBuildings();

            // a szembejovo autok
            DrawOncomingCars();

            // a jatekos kisbusza
            DrawDeliveryCar();

            // az egbolt
            DrawSkybox();

            // felul kozepen, nagy betukkel: kor, kikerult autok, elet, pont, sebesseg
            ImGui.SetNextWindowPos(new Vector2(glWindow.Size.X / 2, 10), ImGuiCond.Always, new Vector2(0.5f, 0f));
            ImGui.Begin("Allapot", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove);
            ImGui.SetWindowFontScale(1.5f);
            ImGui.Text("Kor: " + round + " / 3      Kikerult autok: " + passedCars + " / " + carsToPassPerRound[round - 1]);
            ImGui.Text("Elet: " + lives + "      Pont: " + score + "      Sebesseg: " + carSpeed);
            ImGui.End();

            // bal oldalt, kisebb ablakban az iranyitas
            ImGui.Begin("Iranyitas", ImGuiWindowFlags.AlwaysAutoResize);
            ImGui.Text("Bal/Jobb nyil: savvaltas");
            ImGui.Text("Space: ugras");
            ImGui.Text("C: kamera valtas");
            ImGui.End();

            // a jatek vegen egy ablak a kepernyo kozepen: nyertunk vagy vesztettunk
            if (gameOver || gameWon)
            {
                ImGui.SetNextWindowPos(new Vector2(glWindow.Size.X / 2, glWindow.Size.Y / 2), ImGuiCond.Always, new Vector2(0.5f, 0.5f));
                ImGui.Begin("Jatek vege", ImGuiWindowFlags.AlwaysAutoResize);
                if (gameWon)
                    ImGui.Text("Gyoztel! Mind a 3 kor megvan.");
                else
                    ImGui.Text("Elfogyott az eleted, vege a jateknak!");
                ImGui.Text("Pontszam: " + score);
                ImGui.Text("R: uj jatek");
                ImGui.End();
            }

            controller.Render();
        }

        // texturas objektum rajzolasa a megadott helyre (modell matrix):
        // atadjuk a matrixot, bekotjuk a kepet, es szolunk a shadernek
        private static unsafe void DrawWithTexture(GlObject glObject, Matrix4X4<float> modelMatrix)
        {
            SetModelMatrix(modelMatrix);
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
            // nagy resze elottunk van (-z fele), es 50 egyseg a kisbusz mogott is,
            // hogy a kamera alatt is legyen ut
            var roadTranslation = Matrix4X4.CreateTranslation(0f, -0.05f, -RoadLength / 2 + 50f);
            SetModelMatrix(roadScale * roadTranslation);
            road.Draw();

            // szaggatott csikok a savok kozott: 2 egyseg csik, utana 4 egyseg hely
            for (float z = 50f; z > -RoadLength + 50f; z -= 6f)
            {
                // csak a kisbusz kozeleben rajzoljuk ki (elotte 200 egysegig),
                // a tavoli csikok ugysem latszanak, igy kevesebbet kell rajzolni
                if (z < carZ + 30f && z > carZ - 200f)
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
        }

        private static unsafe void DrawBuildings()
        {
            // a hazak 5-szor nagyobbak, mint a modell, hogy illjenek a kisbuszhoz
            var buildingScale = Matrix4X4.CreateScale(5f, 5f, 5f);
            // a hazak bejarata a -z fele nez, ezert 90 fokkal elforgatjuk oket, hogy az ut fele nezzenek
            var leftRotation = Matrix4X4.CreateRotationY(-(float)Math.PI / 2);
            var rightRotation = Matrix4X4.CreateRotationY((float)Math.PI / 2);

            // 12 egysegenkent egy-egy haz mindket oldalon
            int i = 0;
            for (float z = 50f; z > -RoadLength + 50f; z -= 12f)
            {
                // csak a kisbusz kozeleben levo hazakat rajzoljuk ki (mogotte 30, elotte 500 egysegig),
                // a tobbi ugysem latszik, igy sokkal kevesebbet kell rajzolni
                if (z < carZ + 30f && z > carZ - 500f)
                {
                    // bal oldali haz, a 6 fele haz sorban valtakozik
                    var leftBuilding = buildingScale * leftRotation * Matrix4X4.CreateTranslation(-18f, 0f, z);
                    DrawWithTexture(buildings[i % 6], leftBuilding);

                    // jobb oldali haz, harommal elcsusztatva, hogy ne ugyanaz alljon szemben
                    var rightBuilding = buildingScale * rightRotation * Matrix4X4.CreateTranslation(18f, 0f, z);
                    DrawWithTexture(buildings[(i + 3) % 6], rightBuilding);
                }

                // a fak kisebbek, ezert eleg 300 egysegig kirajzolni oket
                if (z < carZ + 30f && z > carZ - 300f)
                {
                    // egy-egy fa mindket oldalon az ut es a hazak kozott, ket haz kozott feluton
                    var leftTree = Matrix4X4.CreateScale(6f, 6f, 6f) * Matrix4X4.CreateTranslation(-9f, 0f, z - 6f);
                    DrawWithTexture(tree, leftTree);

                    var rightTree = Matrix4X4.CreateScale(6f, 6f, 6f) * Matrix4X4.CreateTranslation(9f, 0f, z - 6f);
                    DrawWithTexture(tree, rightTree);
                }

                // az i akkor is no, ha nem rajzoltunk, igy minden helyen mindig ugyanaz a haz all
                i++;
            }
        }

        private static unsafe void DrawOncomingCars()
        {
            foreach (var car in oncomingCars)
            {
                // a modell eleje a +z fele nez, az pont felenk, ezert nem kell forgatni
                var carModelMatrix = Matrix4X4.CreateTranslation(car.Lane * LaneWidth, 0f, car.Z);
                DrawWithTexture(carModels[car.ModelIndex], carModelMatrix);
            }
        }

        private static unsafe void DrawDeliveryCar()
        {
            // a vezeto szemevel nezetben (1) nem rajzoljuk, mert a kamera benne van
            if (cameraDescriptor.CameraMode != 1)
            {
                // a modell eleje a +z fele nez (a kamera fele), ezert 180 fokkal megforditjuk,
                // hogy elore, az ut fele (-z) nezzen, aztan a helyere (carX, carY, carZ) toljuk
                var deliveryCarModelMatrix = Matrix4X4.CreateRotationY((float)Math.PI) * Matrix4X4.CreateTranslation(carX, carY, carZ);
                DrawWithTexture(deliveryCar, deliveryCarModelMatrix);
            }
        }

        private static unsafe void DrawSkybox()
        {
            // isSkybox: a shader a legtavolabbra teszi, es feny nelkul, csak a kep szinevel rajzolja
            Gl.Uniform1(Gl.GetUniformLocation(program, "isSkybox"), 1);
            // az egbolt mindig a kamera korul van, ezert a kamera helyere toljuk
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

        private static void GlWindow_Closing()
        {
            // bezaraskor felszabaditjuk a GPU-n levo adatokat
            skybox.Dispose();
            deliveryCar.Dispose();
            road.Dispose();
            laneLine.Dispose();
            grass.Dispose();
            foreach (var building in buildings)
                building.Dispose();
            tree.Dispose();
            foreach (var carModel in carModels)
                carModel.Dispose();
        }

        // a ket shader beolvasasa, leforditasa es osszekapcsolasa egy programma (a szeminariumbol)
        private static void SetUpGlProgramAndShaders()
        {
            uint vshader = Gl.CreateShader(ShaderType.VertexShader);
            uint fshader = Gl.CreateShader(ShaderType.FragmentShader);

            // a hatso lapokat nem rajzoljuk ki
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
            // az esetleges korabbi OpenGL hibat lekerdezzuk es toroljuk
            Gl.GetError();

            Gl.GetProgram(program, GLEnum.LinkStatus, out var status);
            if (status == 0)
            {
                Console.WriteLine($"Error linking shader {Gl.GetProgramInfoLog(program)}");
            }
        }

        // szoveges fajl (shader) beolvasasa a programba beepitett fajlok kozul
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

        // a shader valtozoinak (uniformjainak) beallitasa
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

        private static unsafe void SetUniform3(Vector3 value, string variableName)
        {
            int location = Gl.GetUniformLocation(program, variableName);

            if (location == -1)
            {
                throw new Exception($"{variableName} uniform not found on shader.");
            }

            Gl.Uniform3(location, value);
            CheckError();
        }

        private static unsafe void SetUniform1(float value, string variableName)
        {
            int location = Gl.GetUniformLocation(program, variableName);

            if (location == -1)
            {
                throw new Exception($"{variableName} uniform not found on shader.");
            }

            Gl.Uniform1(location, value);
            CheckError();
        }

        // a modell matrix es a normal matrix atadasa a shadernek
        private static unsafe void SetModelMatrix(Matrix4X4<float> modelMatrix)
        {
            // modell matrix: hova kerul az objektum (meretezes, forgatas, eltolas)
            int location = Gl.GetUniformLocation(program, ModelMatrixVariableName);

            if (location == -1)
            {
                throw new Exception($"{ModelMatrixVariableName} uniform not found on shader.");
            }

            Gl.UniformMatrix4(location, 1, false, (float*)&modelMatrix);
            CheckError();

            // normal matrix: a modell matrix inverzenek transzponaltja, eltolas nelkul,
            // ezzel forgatjuk a normalisokat, hogy a feny jol essen a feluletre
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

        // nezeti matrix: honnan (Position) es hova (Target) nez a kamera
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

        // ha az OpenGL hibat jelez, kivetelt dobunk, igy rogton kiderul
        public static void CheckError()
        {
            var error = (Silk.NET.OpenGL.ErrorCode)Gl.GetError();
            if (error != ErrorCode.NoError)
                throw new Exception("GL.GetError() returned " + error.ToString());
        }
    }
}
