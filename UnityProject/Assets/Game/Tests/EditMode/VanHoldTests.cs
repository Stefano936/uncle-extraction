using NUnit.Framework;

namespace UncleExtraction.Tests
{
    /// Sesion 25: cuando se considera que el jugador solto E mientras cierra la camioneta.
    public class VanHoldTests
    {
        [Test]
        public void Van_HoldLapses_OnlyAfterAWholeFrameWithoutE()
        {
            Assert.IsFalse(VanDoors.HoldLapsed(10.25f, 10f, 101, 100), "cuadro lento: la E de ese cuadro todavia no llego");
            Assert.IsTrue(VanDoors.HoldLapsed(10.5f, 10f, 102, 100), "un cuadro entero sin E: se solto");
            Assert.IsFalse(VanDoors.HoldLapsed(10.1f, 10f, 140, 100), "a muchos fps alcanza con 0,15 s de margen (red)");
            Assert.IsTrue(VanDoors.HoldLapsed(10.2f, 10f, 160, 100));
        }
    }
}
