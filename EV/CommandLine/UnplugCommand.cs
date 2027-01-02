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

using org.GraphDefined.Vanaheimr.CLI;
using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.Node.Web;

#endregion

namespace cloud.charging.open.EV.CommandLine
{

    /// <summary>
    /// Unplug this vehicle: leave any 10BASE-T1S bus and forget any SLAC
    /// pairing.
    /// </summary>
    /// <remarks>
    /// The same operation as <c>DELETE /api/v1/link</c> on the Charging page:
    /// both call <see cref="EV.UnplugAsync"/>.
    /// </remarks>
    /// <param name="CLI">The command line of the vehicle to unplug.</param>
    public class UnplugCommand(VehicleCLI CLI) : ACLICommand<VehicleCLI>(CLI),
                                                 ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public static readonly String CommandName = nameof(UnplugCommand)[..^7].ToLowerFirstChar();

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

            try
            {

                var was = await cli.Vehicle.UnplugAsync();

                if (!was)
                    return [ "this vehicle was not plugged in" ];

                cli.Vehicle.Log.Info($"{cli.Caller.Asker} unplugged this vehicle.",
                                     cli.Caller.Tags("15118", "link"));

                return [ "unplugged" ];

            }
            catch (InvalidOperationException e)
            {
                return [ e.Message ];
            }

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} - unplug this vehicle, leaving any bus and forgetting any pairing";

        #endregion

    }

}
