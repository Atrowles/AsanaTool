using AsanaInterface.Interfaces;
using AsanaInterface.Models;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using AsanaEntities;
using AsanaTableStorage.Interfaces;

namespace AsanaInterface
{
    public class AsanaTool
    {

        private readonly IAsanaService _asanaService;
     
        public AsanaTool(IAsanaService asanaService)
        {
            _asanaService = asanaService;
        }

        [FunctionName("AsanaTool")]
        //public void Run([TimerTrigger("0 */60 * * * *")] TimerInfo myTimer, ILogger log) //for release
        public void Run([TimerTrigger("0 */1 * * * *")]
            TimerInfo myTimer, ILogger log)
        {

            log.LogInformation($"C# Timer trigger function executed at: {DateTime.Now}");

            List<UpdateDTO> asanaNumberUpdates = _asanaService.GetAsanaIDsForUpdate();

            //Data<DataItem> teams = _asanaService.GetAsanaSprintTeam();
            //List<Project> projects = _asanaService.GetAsanaProjects(teams);
            //List<UpdateDTO> updates = _asanaService.GetAsanaTasksForUpdate(projects);

            //add in the asana ticket id updates 
            //commented out while we run only for asana id's
            //updates.AddRange(asanaNumberUpdates);

            //this needs changing back to updates when running for all custom fields
            List<string> errors = _asanaService.UpdateAsanaTasks(asanaNumberUpdates);

            //log any errors fed back from our update process
            if (errors.Any())
            {
                foreach (var err in errors) 
                {
                    log.LogError(err); 
                }
            }
        }
    }
        
}
