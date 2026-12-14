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
    /// Run one charging session against the configured station, a named
    /// <c>host:port</c>, or whichever station answers an SDP request.
    /// </summary>
    /// <remarks>
    /// The same operation as <c>POST /api/v1/session</c> and EVCLI's
    /// <c>--charge</c>: all three call <see cref="EV.RunSessionAsync"/>.
    /// </remarks>
    /// <param name="CLI">The command line of the vehicle to charge.</param>
    public class ChargeCommand(VehicleCLI CLI) : ACLICommand<VehicleCLI>(CLI),
                                                 ICLICommand
    {

        #region Data

        /// <summary>
        /// The name this is typed as.
        /// </summary>
        public static readonly String CommandName = nameof(ChargeCommand)[..^7].ToLowerFirstChar();

        private static readonly String[] Options = [ "pause", "pause-resume", "resume" ];

        #endregion

        #region Suggest(Arguments)

        public override IEnumerable<SuggestionResponse> Suggest(String[] Arguments)
        {

            if (Arguments.Length == 1)
            {

                if (CommandName.Equals(Arguments[0], StringComparison.OrdinalIgnoreCase))
                    return Options.Select(option => SuggestionResponse.ParameterPrefix($"{CommandName} {option}"));

                if (CommandName.StartsWith(Arguments[0], StringComparison.OrdinalIgnoreCase))
                    return [ SuggestionResponse.CommandCompleted(CommandName) ];

                return [];

            }

            if (Arguments.Length == 2 &&
                CommandName.Equals(Arguments[0], StringComparison.OrdinalIgnoreCase))
            {

                var typed = Arguments[1];

                return Options.
                           Where(option => option.StartsWith(typed, StringComparison.OrdinalIgnoreCase)).
                           Select(option => option.Equals(typed, StringComparison.OrdinalIgnoreCase)
                                                ? SuggestionResponse.ParameterCompleted($"{CommandName} {option}")
                                                : SuggestionResponse.ParameterPrefix   ($"{CommandName} {option}"));

            }

            return [];

        }

        #endregion

        #region Execute(Arguments, CancellationToken)

        public override async Task<String[]> Execute(String[]           Arguments,
                                                     CancellationToken  CancellationToken)
        {

            String?  connect     = null;
            var      pause       = false;
            var      pauseResume = false;
            String?  resumeFrom  = null;

            for (var i = 1; i < Arguments.Length; i++)
            {

                var word = Arguments[i];

                if (word.Equals("pause", StringComparison.OrdinalIgnoreCase))
                {
                    pause = true;
                }
                else if (word.Equals("pause-resume", StringComparison.OrdinalIgnoreCase))
                {
                    pauseResume = true;
                }
                else if (word.Equals("resume", StringComparison.OrdinalIgnoreCase))
                {

                    if (i + 1 >= Arguments.Length)
                        return [ $"Usage: {Help()}" ];

                    resumeFrom = Arguments[++i].Trim();

                    if (resumeFrom.Length == 0 || resumeFrom.Length % 2 != 0 || !resumeFrom.All(Uri.IsHexDigit))
                        return [ $"'resume' expects a paused session's identification in hexadecimal (an even number of hex digits), got '{resumeFrom}'." ];

                }
                else if (connect is null)
                {
                    connect = word;
                }
                else
                {
                    return [ $"Usage: {Help()}" ];
                }

            }

            if (pause && pauseResume)
                return [ "'pause' ends the session paused and stops there; 'pause-resume' goes on to rejoin it. They ask for different runs." ];

            if (!cli.MayDo(Permission.Run(VehicleAccess.Session), CommandName, out var refused))
                return [ refused ];

            cli.Vehicle.Log.Info(
                $"{cli.Caller.Asker} asked this vehicle to charge {(connect is null ? "at whichever station it finds" : $"at {connect}")}.",
                cli.Caller.Tags("15118", "session")
            );

            var result = await cli.Vehicle.RunSessionAsync(
                             Connect:            connect,
                             Pause:              pause,
                             ResumeFrom:         resumeFrom,
                             PauseResume:        pauseResume,
                             CancellationToken:  CancellationToken
                         );

            var lines = new List<String> { Outcome(result) };

            if (result["battery"] is JObject pack && BatteryOutcome(pack) is { } packOutcome)
                lines.Add($"battery: {packOutcome}");

            if (result.Value<String>("pausedSessionId") is { } pausedId)
                lines.Add($"paused as {pausedId} (rejoin it with 'charge resume {pausedId}')");

            return lines.ToArray();

        }

        #endregion

        #region Help()

        public override String Help()

            => $"{CommandName} [<host:port>] [pause | pause-resume | resume <hex>] - run one charging session";

        #endregion

        #region Outcome(Session) / BatteryOutcome(Battery)

        /// <summary>
        /// How a session went, in one line: what this command answers, and what
        /// EVCLI says on its console after <c>--charge</c> at a start.
        /// </summary>
        public static String Outcome(JObject Session)
        {

            if (Session.Value<String>("outcome") != "completed")
                return Session.Value<String>("error") ?? "the session failed - see the log";

            return String.Create(CultureInfo.InvariantCulture,
                                 $"ISO 15118{Session.Value<String>("protocol")} {Session.Value<String>("mode")} " +
                                 $"with {Session.Value<String>("station")}: " +
                                 $"{Session.Value<Int32>("exchanges")} exchanges, " +
                                 $"{Session.Value<Int64>("bytesOnWire")} bytes on the wire (request side), " +
                                 $"auth {Session.Value<String>("authorization")}, " +
                                 $"setup {Session.Value<String>("sessionSetup")}, " +
                                 $"in {Session.Value<Double>("elapsed_ms") / 1000:F1} s");

        }

        /// <summary>
        /// What the pack did, in one line: the session's own words, without the
        /// <c>"Battery: "</c> prefix they begin with.
        /// </summary>
        public static String? BatteryOutcome(JObject Battery)
        {

            const String name = "Battery: ";

            var described = Battery.Value<String>("describe");

            return described is not null && described.StartsWith(name, StringComparison.Ordinal)
                       ? described[name.Length..]
                       : described;

        }

        #endregion

    }

}
