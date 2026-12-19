/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
    /// Run one SLAC pairing against the configured peer as a standalone check,
    /// without keeping the vehicle plugged in.
    /// </summary>
    /// <remarks>
    /// The same operation as <c>POST /api/v1/configuration/v2g/pair</c> and
    /// EVCLI's <c>--slac</c>: all three call <see cref="EV.PairAsync"/>.
    /// </remarks>
    /// <param name="CLI">The command line of the vehicle to pair.</param>
    public class PairCommand(VehicleCLI CLI) : ACLICommand<VehicleCLI>(CLI),
                                               ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public static readonly String CommandName = nameof(PairCommand)[..^7].ToLowerFirstChar();

        #endregion

        #region Suggest(Arguments)

        public override IEnumerable<SuggestionResponse> Suggest(String[] Arguments)

            => Arguments.Length == 1 &&
               CommandName.StartsWith(Arguments[0], StringComparison.OrdinalIgnoreCase)
                   ? [ SuggestionResponse.CommandCompleted(CommandName) ]
                   : [];

        #endregion

        #region Execute(Arguments, CancellationToken)

        public override async Task<String[]> Execute(String[]           Arguments,
                                                     CancellationToken  CancellationToken)
        {

            if (Arguments.Length > 1)
                return [ $"Usage: {Help()}" ];

            if (!cli.MayDo(Permission.Run(VehicleAccess.V2G), CommandName, out var refused))
                return [ refused ];

            cli.Vehicle.Log.Info(
                $"{cli.Caller.Asker} asked this vehicle to pair over SLAC.",
                cli.Caller.Tags("15118", "slac", "test")
            );

            var paired = await cli.Vehicle.PairAsync(CancellationToken);

            return [ Outcome(paired) ];

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} - run one SLAC pairing against the configured peer without staying plugged in";

        #endregion

        #region Outcome(Pairing)

        /// <summary>
        /// How a SLAC pairing went, in one line: what this command answers,
        /// and what EVCLI says on its console after <c>--slac</c> at a start.
        /// </summary>
        public static String Outcome(JObject Pairing)

            => Pairing.Value<String>("outcome") switch {
                   "paired"          => String.Create(CultureInfo.InvariantCulture,
                                                      $"paired with {Pairing.Value<String>("peer")} in {Pairing.Value<Double>("elapsed_ms"):F0} ms, " +
                                                      $"network {Pairing.Value<String>("nid")}"),
                   "notConfigured"   => "no peer configured - give --slac-peer <host:port>",
                   "cancelled"       => "cancelled",
                   _                 => Pairing.Value<String>("error") ?? "the pairing failed - see the log"
               };

        #endregion

    }

}
