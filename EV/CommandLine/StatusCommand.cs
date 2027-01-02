/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of EV <https://github.com/OpenChargingCloud/EV>
 *
 * Licensed under the Affero GPL license, Version 3.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.gnu.org/licenses/agpl.html
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

#region Usings

using System.Globalization;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.CLI;
using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.Node.Web;

#endregion

namespace cloud.charging.open.EV.CommandLine
{

    /// <summary>
    /// What this vehicle is doing right now: its battery, whether it is plugged
    /// in, its session settings, and whether a session is running or paused.
    /// </summary>
    /// <param name="CLI">The command line of the vehicle to ask.</param>
    public class StatusCommand(VehicleCLI CLI) : ACLICommand<VehicleCLI>(CLI),
                                                 ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public static readonly String CommandName = nameof(StatusCommand)[..^7].ToLowerFirstChar();

        #endregion

        #region Suggest(Arguments)

        public override IEnumerable<SuggestionResponse> Suggest(String[] Arguments)

            => Arguments.Length == 1 &&
               CommandName.StartsWith(Arguments[0], StringComparison.OrdinalIgnoreCase)
                   ? [ SuggestionResponse.CommandCompleted(CommandName) ]
                   : [];

        #endregion

        #region Execute(Arguments, CancellationToken)

        public override Task<String[]> Execute(String[]           Arguments,
                                               CancellationToken  CancellationToken)
        {

            if (Arguments.Length > 1)
                return Task.FromResult<String[]>([ $"Usage: {Help()}" ]);

            if (!cli.MayDo(Permission.Read(VehicleAccess.Vehicle), CommandName, out var refused))
                return Task.FromResult<String[]>([ refused ]);

            var vehicle     = cli.Vehicle;
            var session     = vehicle.SessionSettings;
            var sessionJSON = vehicle.SessionConfigurationJSON();
            var link        = vehicle.LinkJSON;

            var lines = new List<String> {
                $"vehicle   {vehicle.VehicleName}{(vehicle.VIN is not null ? $" ({vehicle.VIN})" : "")}",
                String.Create(CultureInfo.InvariantCulture,
                              $"battery   {vehicle.StateOfCharge_percent:F0} % of {vehicle.BatteryCapacity_kWh:F0} kWh, " +
                              $"asking for {vehicle.MaxChargingPower_kW:F1} kW up to {vehicle.TargetStateOfCharge_percent:F0} %"),
                $"link      {(link is null ? "not plugged in" : $"plugged in over {link.Value<String>("via")} (since {link.Value<String>("since")})")}",
                $"station   {session.Connect ?? "whichever one answers an SDP request"}",
                $"session   {session.ProtocolWritten ?? "both"}, " +
                $"{(session.ModeWritten ?? "dc").ToUpperInvariant()}, " +
                $"TLS {session.TLSWritten ?? "none"}" +
                (session.SLACPeer is not null ? $", SLAC over {session.SLACPeer}" : "")
            };

            var pausedId = sessionJSON.Value<String>("paused");

            lines.Add(
                vehicle.SessionRunning
                    ? "charging  running"
                    : pausedId is not null
                          ? $"charging  paused ({pausedId})"
                          : "charging  idle"
            );

            if (sessionJSON["lastSession"] is JObject last)
                lines.Add($"last run  {ChargeCommand.Outcome(last)}");

            return Task.FromResult(lines.ToArray());

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} - show this vehicle's battery, link, session settings and charging state";

        #endregion

    }

}
