using Silk.NET.Maths;

namespace GrafikaProjekt
{
    internal class CameraDescriptor
    {
        // a harom kamera: 0 = a kisbusz mogott, 1 = a vezeto szemevel, 2 = oldalrol
        public int CameraMode { get; private set; } = 0;

        // a kisbusz helye, a kamera ehhez kepest all
        public Vector3D<float> CarPosition { get; set; } = Vector3D<float>.Zero;

        // C gomb: a kovetkezo kamera, a harmadik utan ujra az elso
        public void SwitchCamera()
        {
            CameraMode = CameraMode + 1;
            if (CameraMode > 2)
                CameraMode = 0;
        }

        /// <summary>
        /// Gets the position of the camera.
        /// </summary>
        public Vector3D<float> Position
        {
            get
            {
                if (CameraMode == 0)
                {
                    // mogotte: 7 egyseggel hatrebb es 3-mal feljebb
                    return CarPosition + new Vector3D<float>(0f, 3f, 7f);
                }
                else if (CameraMode == 1)
                {
                    // a vezeto szemevel: a kisbusz elejen, fejmagassagban
                    return CarPosition + new Vector3D<float>(0f, 1.3f, -1.0f);
                }
                else
                {
                    // oldalrol: az ut jobb oldalan, kicsit feljebb
                    return CarPosition + new Vector3D<float>(10f, 3f, 0f);
                }
            }
        }

        /// <summary>
        /// Gets the target point of the camera view.
        /// </summary>
        public Vector3D<float> Target
        {
            get
            {
                if (CameraMode == 0)
                {
                    // a kisbusz ele, az utra nez
                    return CarPosition + new Vector3D<float>(0f, 1f, -5f);
                }
                else if (CameraMode == 1)
                {
                    // egyenesen elore nez
                    return CarPosition + new Vector3D<float>(0f, 1.3f, -10f);
                }
                else
                {
                    // a kisbuszra nez
                    return CarPosition + new Vector3D<float>(0f, 1f, 0f);
                }
            }
        }

        /// <summary>
        /// Gets the up vector of the camera.
        /// </summary>
        public Vector3D<float> UpVector
        {
            get
            {
                // a felfele irany mindig az y tengely
                return new Vector3D<float>(0f, 1f, 0f);
            }
        }
    }
}
