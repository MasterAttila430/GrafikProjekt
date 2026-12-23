namespace GrafikaProjekt
{
    // egy szembejovo auto adatai
    internal class OncomingCar
    {
        // melyik modell: 0 = sedan, 1 = taxi, 2 = suv, 3 = rendor traktor
        public int ModelIndex;

        // melyik savban jon: -1 = bal, 0 = kozepso, 1 = jobb
        public int Lane;

        // hol tart az uton (z), ez no, ahogy felenk jon
        public float Z;

        // milyen gyorsan jon felenk (egyseg / masodperc)
        public float Speed;
    }
}
