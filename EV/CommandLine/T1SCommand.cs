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

using cloud.charging.open.protocols.WWCP.Node.Web;

#endregion

namespace cloud.charging.open.EV.CommandLine
{

    /// <summary>
    /// Join the coupler's 10BASE-T1S bus for two seconds and leave again, as a
    /// standalone check without keeping the vehicle plugged in.
    /// </summary>
    /// <remarks>
    /// The same operation as EVCLI's <c>--t1s</c>: both call
    /// <see cref="EV.AttachToBusAsync"/>.
    /// </remarks>
    /// <param name="CLI">The command line of the vehicle to attach.</param>
    public class T1SCommand(VehicleCLI CLI) : ACLICommand<VehicleCLI>(CLI),
                                              ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public const String CommandName = "t1s";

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
                $"{cli.Caller.Asker} asked this vehicle to join the 10BASE-T1S bus.",
                cli.Caller.Tags("15118", "t1s", "test")
            );

            var attached = await cli.Vehicle.AttachToBusAsync(CancellationToken);

            return [ Outcome(attached) ];

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} - join the coupler's 10BASE-T1S bus for two seconds and leave again";

        #endregion

        #region Outcome(Attachment)

        /// <summary>
        /// How joining the coupler's bus went, in one line: what this command
        /// answers, and what EVCLI says on its console after <c>--t1s</c> at a
        /// start.
        /// </summary>
        public static String Outcome(JObject Attachment)

            => Attachment.Value<String>("outcome") switch {
                   "attached"        => String.Create(CultureInfo.InvariantCulture,
                                                      $"on the bus as node {Attachment.Value<Int32>("nodeId")} over {Attachment.Value<String>("medium")} " +
                                                      $"in {Attachment.Value<Double>("elapsed_ms"):F0} ms, " +
                                                      $"{Attachment.Value<Int32>("weight")} opportunit{(Attachment.Value<Int32>("weight") == 1 ? "y" : "ies")} per cycle, " +
                                                      $"coordinator {Attachment.Value<String>("coordinator")}"),
                   "notConfigured"   => "no transport configured - give --t1s-transport <kind> or --t1s-bus <group:port>",
                   "declined"        => Attachment.Value<String>("reason") ?? "no bus to join here",
                   "cancelled"       => "cancelled",
                   _                 => Attachment.Value<String>("error") ?? "joining the bus failed - see the log"
               };

        #endregion

    }

}
