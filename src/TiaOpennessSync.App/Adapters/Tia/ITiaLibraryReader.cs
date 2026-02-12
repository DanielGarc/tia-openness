using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TiaOpennessSync.App.Domain;

namespace TiaOpennessSync.App.Adapters.Tia
{
    public interface ITiaLibraryReader
    {
        Task<IReadOnlyList<TiaUdtType>> ReadUdtsAsync(CancellationToken cancellationToken);
    }
}
