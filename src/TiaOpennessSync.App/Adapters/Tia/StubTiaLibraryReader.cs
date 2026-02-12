using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TiaOpennessSync.App.Domain;

namespace TiaOpennessSync.App.Adapters.Tia
{
    public sealed class StubTiaLibraryReader : ITiaLibraryReader
    {
        public Task<IReadOnlyList<TiaUdtType>> ReadUdtsAsync(CancellationToken cancellationToken)
        {
            var udts = new List<TiaUdtType>
            {
                new TiaUdtType(
                    "MotorData",
                    "1.0.0",
                    "AreaA/Drives",
                    new List<UdtField>
                    {
                        new UdtField("Speed", "Real"),
                        new UdtField("Running", "Bool")
                    }),
                new TiaUdtType(
                    "MotorData",
                    "2.0.0",
                    "AreaA/Drives",
                    new List<UdtField>
                    {
                        new UdtField("Speed", "LReal"),
                        new UdtField("Running", "Bool"),
                        new UdtField("FaultCode", "Int")
                    })
            };

            return Task.FromResult((IReadOnlyList<TiaUdtType>)udts);
        }
    }
}
