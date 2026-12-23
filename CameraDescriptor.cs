using Silk.NET.Maths;

namespace GrafikaProjekt
{
    internal class CameraDescriptor
    {
        // a ket kamera: 0 = a kisbusz mogott, 1 = a vezeto szemevel
        public int CameraMode { get; private set; } = 0;

        // a kisbusz helye, a kamera ehhez kepest all
        public Vector3D<float> CarPosition { get; set; } = Vector3D<float>.Zero;

        // C gomb: a masik kamera (0 -> 1 -> 0 ...)
        public void SwitchCamera()
        {
            CameraMode = CameraMode + 1;
            if (CameraMode > 1)
                CameraMode = 0;
        }

        // a kamera helye: a kisbusz helye + egy eltolas, a nezettol fuggoen
        public Vector3D<float> Position
        {
            get
            {
                if (CameraMode == 0)
                {
                    // mogotte: 7 egyseggel hatrebb es 3-mal feljebb
                    return CarPosition + new Vector3D<float>(0f, 3f, 7f);
                }
                else
                {
                    // a vezeto szemevel: a kisbusz elejen, fejmagassagban
                    return CarPosition + new Vector3D<float>(0f, 1.3f, -1.0f);
                }
            }
        }

        // a pont, ahova a kamera nez
        public Vector3D<float> Target
        {
            get
            {
                if (CameraMode == 0)
                {
                    // a kisbusz ele nez, kicsit felfele, hogy tobb latszodjon az egbol
                    return CarPosition + new Vector3D<float>(0f, 2f, -5f);
                }
                else
                {
                    // egyenesen elore nez
                    return CarPosition + new Vector3D<float>(0f, 1.3f, -10f);
                }
            }
        }

        // a kamera felfele iranya: mindig az y tengely
        public Vector3D<float> UpVector
        {
            get
            {
                return new Vector3D<float>(0f, 1f, 0f);
            }
        }
    }
}
