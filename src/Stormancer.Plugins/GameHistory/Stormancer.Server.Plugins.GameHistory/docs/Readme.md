# Game history

Status: Stable, In production, needs improvements, in particular regarding querying.

The game history plugins stores in the database the game sessions that were created during gameplay and the player who joined them. Other plugins might leverage this information either by importing the GameHistoryService class or by implementing `IGameHistoryEventHandler` to react to updates to the game history. The game history automatically record game session settings as set when the game session is created. It does not currently tracks changes to the settings after game session creation. In case you wants to run several games with different settings during a sing game session (for instance changing map, etc..) and use the game history at the same time, we recommend following one of the following approaches:

- **Single gamesession, several games**: The same game session host several games. As the game history record is linked to the game session, you need to store information representing the games in the `CustomData` json field of the history record. However, keep in mind that participants are tracked at the game session scope, so you might not be able to associate them easily with individual games in the session, especially if they can join while the session is running.
- **Change the game flow to change game sessions when a game completes**: This way, you can ensure that one logical game session is associated with one network game session, and one game history, with participant tracking behaving as it's expected to. Additional work is required to ensure that players in the previous game sessions join the same new session between games. This can be done for instance by sharing a unique `groupId` field in the gamesession settings, reusing it between game sessions belonging to the same logical session (or game group). The players who are expected to play in the new gamesession in the group could provide the id to a custom gamefinder that can locate or create game sessions associated with the group when necessary. 

Players are added to game history records when they join a game session and can use the game history update APIs (exposed in `GameHistory.hpp` to provide custom data about their participation. The plugin also records the trust level of players (from 0 to 4: `none,platformAuthenticated,protected through anticheat/Console OS, developer account, fulltrust`) and the platform and associated identity used as their primary identity.

If a dedicated server is associated with the game session, it won't appear in the list until it calls `GameHistoryApi.UpdatePlayerData(...)` to add custom data to the history. 

```mermaid
classDiagram
    GameHistoryRecord "1" --> "*" Participant : Participants
    Participant "*" --> "1" User: User
    class GameHistoryRecord{
      Guid Id
      string Template
      Json Settings
      Json CustomData
      DateTime CreatedOn
      DateTime? CompletedOn
    }
    class Participant{
      Guid? UserRecordId
      Json CustomData
      TrustLevel TrustLevel
      string PlatformUserId
    }
    class User{
        ...
    }
```
## Storing custom data on the game history

Clients can store 

## Querying the game history
### From the Admin web api
Currently the plugin only provides an Admin web API to query the game history through OData (endpoint `GET: {{ADMIN_APP_API}}/_gameHistory/search` ). This Api supports [OData](https://www.odata.org/) for selection, filtering and grouping. 

Exemples:

Querying the game history of a specific player, by `userId`:

```GET:{{ADMIN_APP_API}}/_gameshistory/search?$filter=Participants/any(p:p/UserRecordId eq {{userId}})```

