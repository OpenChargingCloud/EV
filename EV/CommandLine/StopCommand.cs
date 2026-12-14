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

using org.GraphDefined.Vanaheimr.CLI;
using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.Node.Web;

#endregion

namespace cloud.charging.open.EV.CommandLine
{

    /// <summary>
    /// Stop the charging session that is running right now.
    /// </summary>
    /// <remarks>
    /// The same operation as <c>POST /api/v1/session/stop</c> on the Charging
    /// page: both call <see cref="EV.CancelSession"/>.
    /// </remarks>
    /// <param name="CLI">The command line of the vehicle to stop charging.</param>
    public class StopCommand(VehicleCLI CLI) : ACLICommand<VehicleCLI>(CLI),
                                               ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public static readonly String CommandName = nameof(StopCommand)[..^7].ToLowerFirstChar();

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

            if (!cli.MayDo(Permission.Run(VehicleAccess.Session), CommandName, out var refused))
                return Task.FromResult<String[]>([ refused ]);

            if (!cli.Vehicle.SessionRunning)
                return Task.FromResult<String[]>([ "no session is running on this vehicle" ]);

            cli.Vehicle.Log.Info($"{cli.Caller.Asker} asked this vehicle to stop charging.",
                                 cli.Caller.Tags("15118", "session"));

            return Task.FromResult<String[]>([
                       cli.Vehicle.CancelSession()
                           ? "stopping the session"
                           : "no session is running on this vehicle"
                   ]);

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} - stop the charging session that is running";

        #endregion

    }

}
