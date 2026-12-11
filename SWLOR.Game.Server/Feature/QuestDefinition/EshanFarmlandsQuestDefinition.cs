using System.Collections.Generic;
using SWLOR.Game.Server.Service.QuestService;

namespace SWLOR.Game.Server.Feature.QuestDefinition
{
    public class EshanFarmlandsQuestDefinition : IQuestListDefinition
    {
        private readonly QuestBuilder _builder = new();

        public Dictionary<string, QuestDetail> BuildQuests()
        {
            FalseFreightTally();
            return _builder.Build();
        }

        private void FalseFreightTally()
        {
            _builder.Create("eshan_false_freight_tally", "A False Freight Tally")
                .AddState()
                .SetStateJournalText("Corven Tal's shipment of flour and farm eggs went missing. Take the door in the Scraplands to Sluice Nine Exchange. Check his lot number against the Sluice Manifest Terminal north of the bonded warehouse. You don't have to fight the sentry.")
                .AddState()
                .SetStateJournalText("Someone changed the manifest to read 'empty packaging.' The original lot number is still legible underneath and matches Corven's flour sacks and padded egg trays. Take what you found back to Corven Tal in the Farmlands.")
                .AddXPReward(600)
                .AddGoldReward(400);
        }
    }
}
