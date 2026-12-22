using Silk.NET.Maths;
using Silk.NET.OpenGL;
using StbImageSharp;
using System.Globalization;

namespace GrafikaProjekt
{
    internal class ObjectResourceReader
    {
        // obj fajl beolvasasa a Resources mappabol
        // color: milyen szinu legyen az objektum (ha nincs textura)
        // textureName: a textura kepe a Resources mappabol, vagy null, ha nincs
        public static GlObject CreateObjectFromResource(GL Gl, string resourceName, float[] color, string textureName = null)
        {
            List<float[]> objVertices = new List<float[]>();
            List<float[]> objNormals = new List<float[]>();
            List<float[]> objTexCoords = new List<float[]>();

            // minden haromszognel a 3 csucs, a 3 normalis es a 3 textura koordinata indexe
            List<int[]> objFaces = new List<int[]>();
            List<int[]> objFaceNormals = new List<int[]>();
            List<int[]> objFaceTexCoords = new List<int[]>();

            string fullResourceName = "GrafikaProjekt.Resources." + resourceName;
            using (var objStream = typeof(ObjectResourceReader).Assembly.GetManifestResourceStream(fullResourceName))
            using (var objReader = new StreamReader(objStream))
            {
                while (!objReader.EndOfStream)
                {
                    var line = objReader.ReadLine();

                    if (string.IsNullOrWhiteSpace(line) || line.Trim().StartsWith("#"))
                        continue;

                    // tobb szokoz is lehet a reszek kozott
                    var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var lineClassifier = parts[0];
                    var lineData = parts.Skip(1).ToArray();

                    switch (lineClassifier)
                    {
                        case "v":
                            float[] vertex = new float[3];
                            for (int i = 0; i < vertex.Length; ++i)
                                vertex[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objVertices.Add(vertex);
                            break;
                        case "vn":
                            float[] normal = new float[3];
                            for (int i = 0; i < normal.Length; ++i)
                                normal[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objNormals.Add(normal);
                            break;
                        case "vt":
                            // textura koordinata: u, v
                            float[] texCoord = new float[2];
                            for (int i = 0; i < texCoord.Length; ++i)
                                texCoord[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            // az obj fajlban a v = 0 a kep alja, a betoltott kepnel viszont a teteje,
                            // ezert megforditjuk, kulonben rossz szineket kapnank
                            texCoord[1] = 1 - texCoord[1];
                            objTexCoords.Add(texCoord);
                            break;
                        case "f":
                            // egy csucs lehet: v, v/vt, v//vn vagy v/vt/vn
                            int[] vertexIndices = new int[lineData.Length];
                            int[] normalIndices = new int[lineData.Length];
                            int[] texIndices = new int[lineData.Length];
                            for (int i = 0; i < lineData.Length; ++i)
                            {
                                var indices = lineData[i].Split('/');
                                vertexIndices[i] = int.Parse(indices[0]);

                                // 0 jelenti, hogy nincs normalis megadva
                                if (indices.Length >= 3 && indices[2] != "")
                                    normalIndices[i] = int.Parse(indices[2]);
                                else
                                    normalIndices[i] = 0;

                                // a kozepso szam a textura koordinata (v/vt/vn), 0 ha nincs
                                if (indices.Length >= 2 && indices[1] != "")
                                    texIndices[i] = int.Parse(indices[1]);
                                else
                                    texIndices[i] = 0;
                            }

                            // ha negyszog vagy sokszog, haromszogekre bontjuk (0,1,2 / 0,2,3 / ...)
                            for (int i = 2; i < lineData.Length; ++i)
                            {
                                objFaces.Add(new int[] { vertexIndices[0], vertexIndices[i - 1], vertexIndices[i] });
                                objFaceNormals.Add(new int[] { normalIndices[0], normalIndices[i - 1], normalIndices[i] });
                                objFaceTexCoords.Add(new int[] { texIndices[0], texIndices[i - 1], texIndices[i] });
                            }
                            break;
                        // a tobbi sort (g, usemtl, mtllib) kihagyjuk
                    }
                }
            }

            // OpenGL tombok: csucsonkent x, y, z, nx, ny, nz (es ha van textura: u, v)
            List<float> glVertices = new List<float>();
            List<float> glColors = new List<float>();
            List<uint> glIndices = new List<uint>();

            // a mar felvett csucsok, mint a szeminariumban: kulcs a csucs szovegkent, ertek a sorszama
            Dictionary<string, int> glVertexIndices = new Dictionary<string, int>();

            for (int f = 0; f < objFaces.Count; ++f)
            {
                var objFace = objFaces[f];
                var objFaceNormal = objFaceNormals[f];
                var objFaceTexCoord = objFaceTexCoords[f];

                // lapnormalis keresztszorzattal, erre csak akkor van szukseg, ha a fajlban nincs normalis
                var aObjVertex = objVertices[objFace[0] - 1];
                var a = new Vector3D<float>(aObjVertex[0], aObjVertex[1], aObjVertex[2]);
                var bObjVertex = objVertices[objFace[1] - 1];
                var b = new Vector3D<float>(bObjVertex[0], bObjVertex[1], bObjVertex[2]);
                var cObjVertex = objVertices[objFace[2] - 1];
                var c = new Vector3D<float>(cObjVertex[0], cObjVertex[1], cObjVertex[2]);
                var faceNormal = Vector3D.Normalize(Vector3D.Cross(b - a, c - a));

                // a haromszog 3 csucsa
                for (int i = 0; i < 3; ++i)
                {
                    var objVertex = objVertices[objFace[i] - 1];

                    // a csucs: pozicio + normalis
                    List<float> glVertex = new List<float>();
                    glVertex.AddRange(objVertex);

                    if (objFaceNormal[i] > 0)
                    {
                        // a fajlban megadott normalis
                        glVertex.AddRange(objNormals[objFaceNormal[i] - 1]);
                    }
                    else
                    {
                        // nincs megadva, a szamolt lapnormalis
                        glVertex.Add(faceNormal.X);
                        glVertex.Add(faceNormal.Y);
                        glVertex.Add(faceNormal.Z);
                    }

                    // ha van textura, a textura koordinata is a csucshoz tartozik
                    if (textureName != null)
                    {
                        if (objFaceTexCoord[i] > 0)
                        {
                            glVertex.AddRange(objTexCoords[objFaceTexCoord[i] - 1]);
                        }
                        else
                        {
                            glVertex.Add(0f);
                            glVertex.Add(0f);
                        }
                    }

                    // ha ilyen csucs meg nem volt, felvesszuk
                    var glVertexStringKey = string.Join(" ", glVertex);
                    if (!glVertexIndices.ContainsKey(glVertexStringKey))
                    {
                        glVertices.AddRange(glVertex);
                        glColors.AddRange(color);
                        glVertexIndices.Add(glVertexStringKey, glVertexIndices.Count);
                    }

                    // a haromszogbe a csucs sorszama kerul
                    glIndices.Add((uint)glVertexIndices[glVertexStringKey]);
                }
            }

            // a textura kepe, ha van
            ImageResult textureImage = null;
            if (textureName != null)
                textureImage = GlObject.ReadTextureImage(textureName);

            return GlObject.CreateGlObjectFromDescriptions(Gl, glVertices.ToArray(), glColors.ToArray(), glIndices.ToArray(), textureImage);
        }
    }
}
