using AsanaEntities;
using AsanaTableStorage.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using System;
using System.Linq;
using System.Threading.Tasks;


namespace AsanaTableStorage.Classes
{
    public class TableStorageRepository : ITableStorageRepository
    {
        private const string AsanaTableName = "AsanaTickets";
        private const string AsanaIdTableName = "AsanaTicketID";
        private const string AsanaIdLogTableName = "AsanaLog";
        private readonly DataSettings _dataSettings;
        private readonly CloudStorageAccount _storageAccount;
        private readonly CloudTable _table;
        private readonly CloudTable _tableID;
        private readonly CloudTable _tableLog;
        private readonly CloudTableClient _tableClient;

        public TableStorageRepository(IOptions<DataSettings> dataSettings)
        {
            _dataSettings = dataSettings.Value;

            _storageAccount = CloudStorageAccount.Parse(_dataSettings.AzureWebJobsStorage);

            _tableClient = _storageAccount.CreateCloudTableClient();
            _table = _tableClient.GetTableReference(AsanaTableName);
            _tableID = _tableClient.GetTableReference(AsanaIdTableName);
            _tableLog = _tableClient.GetTableReference(AsanaIdLogTableName);

            _table.CreateIfNotExistsAsync().Wait();
            _tableID.CreateIfNotExistsAsync().Wait();
            _tableLog.CreateIfNotExistsAsync().Wait();
        }

        private bool AddOrUpdateNextId(AsanaNextIdEntity asanaTableEntity)
        {
            try
            {
                var updateOperation = TableOperation.InsertOrReplace(asanaTableEntity);
                _tableID.ExecuteAsync(updateOperation).Wait();
                Console.WriteLine($"Asana Id incremented : '{asanaTableEntity.AsanaId}'");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception thrown inserting new row: '{ex}'");
                return false;
            }
        }

        public bool AddAsanaTicket(AsanaTableEntity asanaTableEntity)
        {
            try
            {
                var nextIdEntity = new AsanaNextIdEntity() { AsanaId = asanaTableEntity.AsanaId, RowKey = "1" }; //need to set row key

                //add
                this.AddOrUpdateNextId(nextIdEntity);

                var insertOperation = TableOperation.InsertOrReplace(asanaTableEntity);
                _table.ExecuteAsync(insertOperation).Wait();
                Console.WriteLine($"Asana Ticket Entry created: '{asanaTableEntity.AsanaId}'");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception thrown inserting new row: '{ex}'");
                return false;
            }
        }

        public string AddOrUpdateLogEntry(AsanaIdLogEntity asanaLogEntity)
        {
            try
            {
                var updateOperation = TableOperation.InsertOrReplace(asanaLogEntity);
                _tableLog.ExecuteAsync(updateOperation).Wait();
                Console.WriteLine($"Log updated : '{asanaLogEntity.RowKey}'");
                return asanaLogEntity.RowKey;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception thrown inserting new row for log table: '{ex}'");
                return null;
            }
        }

        public int? GetLatestAsanaTicket()
        {
            var query = new TableQuery<AsanaNextIdEntity>
            {
                FilterString = TableQuery.CombineFilters(
                    TableQuery.GenerateFilterCondition("PartitionKey", QueryComparisons.Equal, "AsanaNextId"),
                    TableOperators.And,
                    TableQuery.GenerateFilterCondition("RowKey", QueryComparisons.Equal, "1"))
            };
            try
            {
                var queryTask = Task.Run(() => _tableID.ExecuteQuerySegmentedAsync(query, null));
                queryTask.Wait();
                if (queryTask.Result?.Results != null && queryTask.Result.Results.Any())
                {
                    var nextId = queryTask.Result.Results.Max(x => x.AsanaId);
                    if (nextId != null)
                        return nextId + 1;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception thrown getting new id '{ex}'");
                return null;
            }

            return 1;
        }

        public AsanaTableEntity GetAsanaIdForTaskId(string id)
        {
            var query = new TableQuery<AsanaTableEntity>
            {
                FilterString = TableQuery.CombineFilters(
                    TableQuery.GenerateFilterCondition("PartitionKey", QueryComparisons.Equal, "AsanaTicket"),
                    TableOperators.And,
                    TableQuery.GenerateFilterCondition("RowKey", QueryComparisons.Equal, id))
            };
            try
            {
                var queryTask = Task.Run(() => _table.ExecuteQuerySegmentedAsync(query, null));
                queryTask.Wait();
                if (queryTask?.Result?.Results != null && queryTask.Result.Results.Any())
                    return queryTask.Result.Results.SingleOrDefault();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception thrown getting new Asana id using task id '{ex}'");
            }

            return null;
        }
    }
}
