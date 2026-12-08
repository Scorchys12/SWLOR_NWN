using System.Collections.Generic;
using SWLOR.Game.Server.Service.QuestService;

namespace SWLOR.Game.Server.Feature.QuestDefinition
{
    public class VerdantCrownQuestDefinition : IQuestListDefinition
    {
        private readonly QuestBuilder _builder = new();

        public Dictionary<string, QuestDetail> BuildQuests()
        {
            WarmthUnderStone();
            LastShuttleLedger();
            FirstPress();

            return _builder.Build();
        }

        private void WarmthUnderStone()
        {
            _builder.Create("eshan_warmth_under_stone", "Warmth Under Stone")
                .AddState()
                .SetStateJournalText("Lethra Sorn at the Verdant Gardens gave you the healthy reading for the orchard's heated stone channels. Inspect the Frosted Bed Plate on the public path just east of the orchard fence.")
                .AddState()
                .SetStateJournalText("The bed plate shows that heat has stopped reaching the orchard branch. Take the shuttle to the Shuttle Yard and inspect the Heat Service Readout on the public apron north of the generator enclosure.")
                .AddState()
                .SetStateJournalText("The main supply is steady. The fault is isolated to the orchard branch. Return to Lethra Sorn at the Verdant Gardens and report your diagnosis; the orchard fund will pay you for the inspection.")
                .AddXPReward(700)
                .AddGoldReward(350);
        }

        private void LastShuttleLedger()
        {
            _builder.Create("eshan_last_shuttle_ledger", "Last Shuttle Ledger")
                .AddState()
                .SetStateJournalText("Seris Kaal asked you to verify the two shuttle boards. Read the Shuttle Departure Ledger in the Shuttle Yard, just east of the shuttle approach.")
                .AddState()
                .SetStateJournalText("The yard ledger shows a road advisory that did not reach the other end. Take the shuttle to Verdant Gardens and compare the Garden Arrival Board near the landing.")
                .AddState()
                .SetStateJournalText("You confirmed the garden board still shows an old clearance. Return to Seris Kaal in the Shuttle Yard and advise what the corrected notice should emphasize for passengers.")
                .AddXPReward(700)
                .AddGoldReward(350);
        }

        private void FirstPress()
        {
            _builder.Create("eshan_first_press", "First Press")
                .AddState()
                .SetStateJournalText("Lethra Sorn entrusted you with a basket of bruised but sound crown apples. Take her windfalls to Nali Rehn, the cook at the noodle counter north of the fenced orchard in the Verdant Gardens.")
                .AddState()
                .SetStateJournalText("Nali Rehn has the windfalls and enough apples for one first batch. Help her decide whether to serve it to the shuttle queue or reserve it for the orchard volunteers. She can pay you for the delivery once you have chosen.")
                .AddXPReward(600)
                .AddGoldReward(400);
        }
    }
}
