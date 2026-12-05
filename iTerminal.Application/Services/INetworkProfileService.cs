using iTerminal.Domain.Model.Network;

namespace iTerminal.Application.Services;

public interface INetworkProfileService
{
    IReadOnlyList<NetworkConnectionProfile> GetAll();
    NetworkConnectionProfile? Get(string id);
    void Save(NetworkConnectionProfile profile);
    void Delete(string id);
}
