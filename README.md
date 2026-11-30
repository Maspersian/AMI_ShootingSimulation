# AMI Shooting Simulation

Unity 3D shooting simulation for the AMI Game Developer Assessment.
One shooter fires at one circular target with mouse clicks. Sessions last at most 60 seconds or 10 shots.
Results are saved to MySQL, sessions can be replayed and analysed, a UDP listener receives messages
on several ports, and a CSV/HTML report can be exported.

Author: [Muhammed Afnan S]  |  Unity 6.6 (6000.6.3f1)  |  Windows 10/11

## 1. Requirements
- Unity 6.6 (6000.6.3f1) to open the project (optional if you only run the build)
- MySQL Server 8.4 LTS (MySQL Workbench optional)
- Windows PowerShell (only for the UDP demo script)

## 2. Project layout
```
Assets/_Project/Scripts/   Core, Player, Target, Scoring, Session, Shooting, Recording,
                           Replay, Analysis, Database, Networking, Reporting, UI, Utilities
Assets/StreamingAssets/    db_config.example.json, udp_config.json (db_config.json is git-ignored)
Database/                  schema.sql, create_app_user.sql
Tools/                     udp_demo.ps1
SampleReport/              example exported reports
Build/                     runnable Windows build
```
Third-party packages: NuGetForUnity (package manager) and MySqlConnector 3.0.0 (MySQL driver).
Both are already in the project (Packages/manifest.json and Assets/Packages).

## 3. Database setup
1. Install MySQL Server 8.4 LTS (service on port 3306) and remember the `root` password.
2. In MySQL Workbench (or the mysql client), connected as `root`, run `Database/schema.sql`.
   It creates the database `ami_shooting` with the tables `shooters`, `sessions` and `shots`.
3. Open `Database/create_app_user.sql`, replace `CHANGE_ME_STRONG_PASSWORD` with your own password,
   and run it. It creates the user `ami_app` with SELECT, INSERT and UPDATE rights on `ami_shooting` only.
4. Copy `Assets/StreamingAssets/db_config.example.json` to `db_config.json` in the same folder
   (in the build: `AMI_ShootingSimulation_Data/StreamingAssets/`) and enter the password:
```json
{ "host": "127.0.0.1", "port": 3306, "database": "ami_shooting",
  "user": "ami_app", "password": "YOUR_PASSWORD", "useTls": false }
```
   Environment variables override the file: `AMI_DB_HOST`, `AMI_DB_PORT`, `AMI_DB_NAME`,
   `AMI_DB_USER`, `AMI_DB_PASSWORD`, `AMI_DB_TLS`. No password is stored in the code or in Git.
   `useTls` is false because the server runs on the same PC; set it to true for a remote server.

Stored data: shooter, session ID, date, duration, completion status, end reason, total score, shot count,
and for each shot its order, time, hit/miss, points and zone.
Trajectory, bullet paths and replay data are **never** stored in MySQL.

## 4. Running a session
1. Start `Build/AMI_ShootingSimulation.exe` (or press Play in Unity with scene `Main`).
2. **START** begins the session: 60 seconds, maximum 10 shots. Left-click on the target to shoot.
3. **PAUSE** stops the timer and blocks shooting; **RESUME** continues without losing shots.
4. **RESTART** shows a warning; confirming discards the current shots and score and starts a new session.
   Discarded sessions are never saved.
5. **END** (or 60 s, or the 10th shot) ends the session. The result is archived in memory and saved to MySQL.
6. The right panel shows the database status (saving / saved / failed). If saving fails the result stays
   in memory and **RETRY SAVE** saves it later without creating duplicates.

### Scoring
| Zone | Radius from centre | Points |
|---|---|---|
| Bullseye (yellow) | up to 0.20 m | 10 |
| Inner (red) | up to 0.40 m | 8 |
| Middle (blue) | up to 0.60 m | 6 |
| Outer (black) | up to 0.80 m | 4 |
| Edge (white) | up to 1.00 m | 2 |
| Outside the target | more than 1.00 m | 0 (miss) |

A shot exactly on a ring line scores the higher zone.

## 5. Replay and analysis
After a session ends (and while no session is running) click **ANALYSIS**. The overlay shows the numbered bullet
marks, trajectory lines, impact positions, the shot log with timing, and statistics. **REPLAY** plays the shots
in their original order and timing (1x/2x/4x) as often as you like. **PREV/NEXT SESSION** switches sessions.
This data stays inside the application.

## 6. UDP listener
- Ports and bind address come from `StreamingAssets/udp_config.json` (default `127.0.0.1`, ports 5001, 5002, 5003),
  or from the `UdpService` object in the Inspector.
- One background thread per port; messages pass through a thread-safe queue to the main thread.
- Message format: `COMMAND|payload`, UTF-8 text, one message per datagram, maximum 1024 bytes.
  COMMAND is 1-32 characters (letter first, then letters, digits or `_`). Anything else is counted as malformed.
- Start/stop with the **START UDP / STOP UDP** buttons (it also starts automatically).
- Demo (the panel shows counters per port and a main-thread heartbeat):
```
powershell -ExecutionPolicy Bypass -File .\Tools\udp_demo.ps1 -Mode basic
powershell -ExecutionPolicy Bypass -File .\Tools\udp_demo.ps1 -Mode malformed
powershell -ExecutionPolicy Bypass -File .\Tools\udp_demo.ps1 -Mode flood -Count 6000
```
During the flood the frame rate stays high and a running session keeps working.

## 7. Report export
Click **EXPORT** after a session. Two files are written to `Documents\AMI Shooting Simulation Reports`:
a CSV (editable in Excel) and an HTML page (open it and use Print / Save as PDF).
Both contain the shooter, session ID, scenario, target details, date, duration, status, total score, shot count,
every shot (order, time, mouse position, impact position, hit/miss, points) and an analysis section.
Examples are in `SampleReport/`.

## 8. Testing
`SessionConsistencyChecker` validates every finished session (shot count, order, timing, score sum, end reason,
re-scoring of every shot) and logs `[Check] ... OK` in the Console.

## 9. Known limitations
- Sessions live in memory until the program closes; use RETRY SAVE or EXPORT before quitting if a save failed.
- The UDP listener receives and displays messages; it does not control the shooting.
- Dates are stored in the local time of the computer.

## 10. Troubleshooting
| Message | Cause |
|---|---|
| Database not configured | `db_config.json` missing or still has the placeholder password |
| Access denied | wrong user or password in `db_config.json` |
| Cannot reach MySQL | MySQL service is not running |
| Database/table not found | run `schema.sql` |
| Bind failed on a port | another program uses that port; change it in `udp_config.json` |