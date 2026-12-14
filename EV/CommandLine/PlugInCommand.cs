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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.CLI;
using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.Node.Web;

#endregion

namespace cloud.charging.open.EV.CommandLine
{

    /// <summary>
    /// Plug this vehicle in - directly, over SLAC, or onto a coupler's
    /// 10BASE-T1S bus - and hold the link until unplugged.
    /// </summary>
    /// <remarks>
    /// The same operation as <c>POST /api/v1/link</c> on the Charging page:
    /// both call <see cref="EV.PlugInAsync"/>.
    /// </remarks>
    /// <param name="CLI">The command line of the vehicle to plug in.</param>
    public class PlugInCommand(VehicleCLI CLI) : ACLICommand<VehicleCLI>(CLI),
                                                 ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public static readonly String CommandName = nameof(PlugInCommand)[..^7].ToLowerFirstChar();

        private static readonly String[] Media = [ "direct", "slac", "t1s" ];

        #endregion

        #region Suggest(Arguments)

        public override IEnumerable<SuggestionResponse> Suggest(String[] Arguments)
        {

            if (Arguments.Length == 1)
            {

                if (CommandName.Equals(Arguments[0], StringComparison.OrdinalIgnoreCase))
                    return Media.Select(medium => SuggestionResponse.ParameterPrefix($"{CommandName} {medium}"));

                if (CommandName.StartsWith(Arguments[0], StringComparison.OrdinalIgnoreCase))
                    return [ SuggestionResponse.CommandCompleted(CommandName) ];

                return [];

            }

            if (Arguments.Length == 2 &&
                CommandName.Equals(Arguments[0], StringComparison.OrdinalIgnoreCase))
            {

                var typed = Arguments[1];

                return Media.
                           Where(medium => medium.StartsWith(typed, StringComparison.OrdinalIgnoreCase)).
                           Select(medium => medium.Equals(typed, StringComparison.OrdinalIgnoreCase)
                                                ? SuggestionResponse.ParameterCompleted($"{CommandName} {medium}")
                                                : SuggestionResponse.ParameterPrefix   ($"{CommandName} {medium}"));

            }

            return [];

        }

        #endregion

        #region Execute(Arguments, CancellationToken)

        public override async Task<String[]> Execute(String[]           Arguments,
                                                     CancellationToken  CancellationToken)
        {

            if (Arguments.Length > 2)
                return [ $"Usage: {Help()}" ];

            var medium = LinkMedium.Direct;

            if (Arguments.Length == 2 && !EV.TryParseMedium(Arguments[1], out medium))
                return [ $"Usage: {Help()}" ];

            if (!cli.MayDo(Permission.Run(VehicleAccess.V2G), CommandName, out var refused))
                return [ refused ];

            cli.Vehicle.Log.Info(
                $"{cli.Caller.Asker} asked this vehicle to plug in {(medium == LinkMedium.Direct ? "directly" : $"over {EV.Write(medium)}")}.",
                cli.Caller.Tags("15118", "link")
            );

            var result = await cli.Vehicle.PlugInAsync(medium, CancellationToken: CancellationToken);

            return [ Outcome(result) ];

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} [direct|slac|t1s] - plug this vehicle in and hold the link until unplugged (default: direct)";

        #endregion

        #region Outcome(Link)

        /// <summary>
        /// How plugging in went, in one line.
        /// </summary>
        public static String Outcome(JObject Link)
        {

            var outcome = Link.Value<String>("outcome");

            if (outcome == "pluggedIn")
            {

                var via = Link.Value<String>("via");

                if (via == "slac" && Link["slac"] is JObject slac)
                    return $"plugged in over slac (peer {slac.Value<String>("peer")}, network {slac.Value<String>("nid")})";

                if (via == "t1s" && Link["t1s"] is JObject t1s)
                    return $"plugged in over t1s (node {t1s.Value<Int32>("nodeId")} on {t1s.Value<String>("medium")})";

                return "plugged in directly";

            }

            return outcome switch {
                       "cancelled"  => "cancelled",
                       _            => Link.Value<String>("error") ?? "plugging in failed - see the log"
                   };

        }

        #endregion

    }

}
