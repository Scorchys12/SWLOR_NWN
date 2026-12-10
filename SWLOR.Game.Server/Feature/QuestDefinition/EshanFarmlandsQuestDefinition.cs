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
                .SetStateJournalText("Corven in the Eshan Farmlands lost a shipment of flour and farm eggs. Enter Sluice Nine from the Scraplands and compare his lot number with the Sluice Manifest Terminal north of the bonded warehouse. The droid in the warehouse is not your objective.")
                .AddState()
                .SetStateJournalText("The manifest calls Corven's shipment empty packaging, but its erased lot number matches the flour sacks and padded egg trays. Return to Corven in the Eshan Farmlands with what you found.")
                .AddXPReward(600)
                .AddGoldReward(400);
        }
    }
}
