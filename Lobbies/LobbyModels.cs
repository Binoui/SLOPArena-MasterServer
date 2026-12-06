using MasterServer.Rooms;
// MasterServer/Lobbies/LobbyModels.cs
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasterServer.Lobbies;

/// <summary>
/// A player present in a lobby. Lobby state is in-memory and ephemeral
/// (see ADR-0004, docs/adr/): the master server is the lobby authority only while up.
/// </summary>
/// <remarks>
/// Glossary alignment (issue #7): the C# properties are <c>Username</c>/<c>Character</c>,
/// but the SignalR wire keys stay <c>name</c>/<c>characterSelection</c> (pinned via
/// <see cref="JsonPropertyNameAttribute"/>). The client (SlopArena repo) parses those
/// exact keys in <c>LobbyPayloadCodec</c>, so the wire cannot change until both repos
/// ship in lockstep.
/// </remarks>
public sealed record LobbyPlayer(
    long SteamId,
    [property: JsonPropertyName("name")] string Username,
    [property: JsonPropertyName("characterSelection")] string? Character,
    bool LockedIn,
    bool IsHost,
    int EntityId = 0, string Camp = "", byte Colour = 0, string? DisplayName = null);

/// <summary>
/// Full lobby membership snapshot pushed on any change via <c>LobbyUpdated</c>.
/// </summary>
public sealed record LobbySnapshot(Guid ServerId, IReadOnlyList<LobbyPlayer> Players);

/// <summary>
/// Payload of the <c>MatchStarting</c> push broadcast when the host starts
/// (transitions lobby → char select). Character selections are null at this
/// point; players pick on the char-select screen.
/// </summary>
public sealed record MatchStartingConfig(Guid ServerId, IReadOnlyList<LobbyPlayer> Players);

/// <summary>Master-issued Steam routing coordinates; all identities serialize losslessly.</summary>
public sealed record SteamMatchDescriptor(
    string Transport,
    string ServerSteamId,
    Guid MatchId,
    int VirtualPort,
    int ProtocolVersion,
    string ContentHash,
    DateTimeOffset AdmissionExpiresAtUtc)
{
    // 11: World Snapshot v2 and Match formats (ADR-0040 in the game repository).
    // 12: returning projectiles. 13: leader-selected co-op friendly fire at Match setup.
    // 14: Versus Slopball camps, points and serves.
    // 16: match content pins the exact baked arena digest alongside the character catalog.
    // 20: Mayhem online and the three-value friendly-fire start contract.
    // 22: JUMP! rings and BREAK OUT! runtime solids, snapshot 12 and World Frame 7.
    // 23-28: progressive locomotion, run-attack carry, homing dash arrival, Bashie's shell stance
    //        and Beeline aim/arrival changes; Master payloads unchanged.
    // 29-31: ground start, Cyclone Kick, capsule hurtboxes, grab rework, Nyx, Wibou, FightGuy
    //        and Manki kit changes (playtest.38); Master payloads unchanged.
    // 32: one command grab (ADR-0057) for FightGuy and Nyx (playtest.40); Master payloads unchanged.
    // 33: Manki mines/charged rocket/Kamikaze startup (ADR-0049), walk + takeoff cap (ADR-0058), Nyxxie
    //     overhead (playtest.41); Master payloads unchanged.
    // 34: normals renumbered 1/2/3, Sir Bonk Leap of Faith/Joust/lid, Manki Head Slam + Double Fist Slam,
    //     wall jump, Wibou counter, Nyx round 2 (playtest.42); Master payloads unchanged.
    // 35: Shared Replay file and GameHost recording (ADR-0060, playtest.44); Master payloads unchanged.
    // 36: Replay player display names (ADR-0060, playtest.47); match-start players carry optional displayName.
    // 37: replay viewer cursor fix and docs (playtest.48); Master payloads unchanged.
    // 38: stage hazards and Manki Mayhem channels (playtest.49); in-game feedback reports.
    // 39: Shared body pose clock, Mayhem remixes and finale, victory/defeat poses (playtest.51); Master
    //     payloads unchanged.
    public const int Protocol = 39;
}


/// <summary>Match push sent only to its locked-in roster.</summary>
public sealed record MatchStartedConfig(
    Guid ServerId,
    IReadOnlyList<LobbyPlayer> Players,
    int MatchPort = 0,
    string ArenaName = "",
    JsonElement? Content = null,
    SteamMatchDescriptor? Descriptor = null,
    Guid? RoomId = null,
    Guid MatchId = default,
    string? CatalogHash = null,
    string? ServerAddress = null,
    string Format = RoomFormats.Stock,
    string FriendlyFire = "off", bool BallOnly = false);

/// <summary>
/// Result of a player entering a GameServer. <c>Success</c> means a waiting
/// roster slot was admitted. <c>GameServerAdmitted</c> means physical
/// GameServer membership was admitted; it remains true when the waiting roster
/// is full and <c>Error</c> is <c>lobby_full</c>-equivalent.
/// </summary>
public sealed record JoinLobbyResult(
    bool Success,
    string? Error,
    LobbyPlayer? Player,
    LobbySnapshot? Snapshot,
    LeaveLobbyResult? Departure,
    bool GameServerAdmitted = false);

/// <summary>GameHost match-start response. Master forwards authoritative content unchanged.</summary>
public sealed record MatchLaunchResult(int MatchPort, JsonElement Content,
    SteamMatchDescriptor? Descriptor = null, Guid MatchId = default);

/// <summary>
/// Result of a player leaving a lobby (or disconnecting). <c>ServerId</c> is null
/// when the connection was not in any lobby.
/// </summary>
public sealed record LeaveLobbyResult(
    Guid? ServerId,
    LobbyPlayer? Player,
    LobbySnapshot? Snapshot);

/// <summary>
/// Result of a host calling <c>HostStart</c>. Non-host callers get <c>Success=false</c>.
/// </summary>
public sealed record HostStartResult(bool Success, string? Error, MatchStartingConfig? Config);

/// <summary>
/// Result of a player calling <c>SelectCharacter</c> (lock-in). Carries the
/// updated player and full snapshot for the <c>CharacterSelected</c> +
/// <c>LobbyUpdated</c> broadcasts.
/// </summary>
public sealed record SelectCharacterResult(
    bool Success,
    string? Error,
    LobbyPlayer? Player,
    LobbySnapshot? Snapshot);

/// <summary>
/// Result of a host calling <c>StartMatch</c> from char select. Requires all
/// players locked in (minimum 2). Non-host or unlocked players get
/// <c>Success=false</c>.
/// </summary>
public sealed record StartMatchResult(bool Success, string? Error, MatchStartedConfig? Config);
