using AsanaEntities;

namespace AsanaTableStorage.Interfaces
{
    public interface ITableStorageRepository
    {
        bool AddAsanaTicket(AsanaTableEntity asanaTableEntity);
        int? GetLatestAsanaTicket();
        AsanaTableEntity GetAsanaIdForTaskId(string id);
        string AddOrUpdateLogEntry(AsanaIdLogEntity asanaLogEntity);
    }

}