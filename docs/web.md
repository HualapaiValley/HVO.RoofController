# Web UI

The web UI (`HVO.RoofControllerV4.Web`) is the roof controller's browser interface for phones, tablets and desktops. It
runs in the controller's container as a process of its own, on port 8088
([The container's application processes](deployment.md#the-containers-application-processes)). It is a client of the controller, like
[`hvo-roof`](cli.md): it calls the controller's REST API and follows its live status hub, over the container's
loopback, and never drives the HAT itself. The controller decides what each person may do. The web UI only uses their
role to choose what to offer.

The responsive design follows the approved RoofController prototype: a roof overview, controls beside the camera,
and detailed readings beside command feedback. Other pages use the same titled panels, grouped fields and inline
reviews. People lists become labelled records on narrow screens, keeping each editor next to its target. Navigation,
forms and secondary screens reflow from 320 CSS pixels; actions and fields have at least 48px touch targets.

Web owns its HVO Dark stylesheet and local assets. Its colours mirror all 20 roles in the
[source-pinned contract](ui-redesign/design-contract.md); there is no shared theme RCL. Bootstrap Icons fonts and
both Bootstrap MIT notices remain bundled with Web. The old unused OpenSans files are removed, and the font stack
uses installed system fonts without a remote font request.

Use Tab to navigate, visible outlines to identify focus, and Escape to cancel an inline editor or review. Opening an
editor focuses its first field; cancelling returns focus to its action. Invalid fields reference their error message.
The red Stop action keeps its identity under keyboard focus.

![The roof page on a desktop: the navigation, the mode banner, the position and the controls, the roof camera, the status, and the Stop bar at the bottom](images/web/02-roof-desktop.jpg)

## Reaching it

Open `https://<pi>:8088/` (the deploy script and the `pi` Compose profile serve HTTPS; `ALLOW_INSECURE_HTTP=true` and
`pi-lan-http` serve `http://`). Browsers must trust the certificate
([deployment.md](deployment.md#2-tls-certificate)). A page opened while signed out goes to the sign-in page, and back
to the page after signing in.

## Signing in

People sign in with their name and password, which the web UI checks at the controller (`POST Auth/Session`: see
[Signing in](security.md#signing-in)). An admin adds people on the People page, or with `hvo-roof setup --create-admin`
for the first admin ([cli.md](cli.md#setup)). Nobody can sign in while the controller is stopped or not answering, so
above the form the sign-in page says whether it is running and ready: the [Health](#health) page's headline (for
example "The controller is stopped after repeated crashes"), from the same anonymous readiness check and the
supervisor's state, without the details. It is checked at most once per `StatusRefreshSeconds`, whatever the number of
pages, and when the check itself fails the page says nothing rather than something old.

<p>
  <img src="images/web/01-signin-phone.jpg" alt="The sign-in page on a phone: the mode banner, the controller's status, the name and password fields, Sign in, and the Stop bar" width="240">
  <img src="images/web/01-signin-desktop.jpg" alt="The sign-in page on a desktop: the mode banner, the controller's status and the sign-in form" width="520">
</p>

- The web UI keeps the controller's session in the `hvo.roof.web` cookie: HttpOnly, `SameSite=Strict`, sent over HTTPS
  only when the page was served over HTTPS, and never lasting longer than the session (12 hours by default:
  `SessionLifetime`). It does not slide: the person signs in again when the session ends.
- A wrong name or password always says the same thing. After `SignInAttemptsPerMinute` attempts from one address in a
  minute (10 by default), the web UI refuses more before asking the controller; the controller's own lockout
  (`LockoutThreshold`) applies as well.
- **Sign out** ends the session here at once, then at the controller (when the controller does not answer, its session
  idles out there), and removes the person's Stop pass ([Stop](#stop)). The sign-in page then says
  `You are signed out.`, in each of their open pages too. An admin ending the session on the People page, or the
  person's password being changed elsewhere, ends it as well: the next thing the page does sends it to the sign-in
  page, which says the session ended, and their Stop pass stays.
- **Change password** (the person's name at the top of the page) changes it at the controller. The person's other
  sessions end; this one stays open. When the controller's answer never comes (it did not answer in time, or could not
  be reached), the page cannot tell whether the password changed, and says so: signing in with the new one finds out.
- Only a signed-in person may open a live page. The sign-in page is a plain form that needs no live connection.
- An address the web UI does not have shows a plain **Not found** page (404), to anyone, signed in or not.

## Pages

| Page | Who sees it | What it has |
|------|-------------|-------------|
| Roof (`/`) | everyone | The position, what was commanded, Open, Close and Clear fault (Operator and Admin), the operator lease while a move started here runs, the roof camera, the [Alpaca](#alpaca) panel, and the status in detail. |
| Health (`/health`) | everyone | Whether the controller is running and ready, the container's supervisor, and the controller's health checks, the worst first. Checked again every `StatusRefreshSeconds`. |
| Settings (`/settings`) | everyone | The settings by group, from the controller's catalogue: those the person's role may read, and the controller says which of them they may change. |
| History (`/history`) | everyone | The roof commands the controller was sent, accepted or refused, newest first: the person's own, or everyone's for an admin, who may pick one person or key. |
| People (`/people`) | Admin | People (add, display and short names, role, password, kiosk PIN, remove, with each one's login type and last sign-in), API keys (add, rotate, change, remove, the Alpaca accounts' roles too) and sessions (end). |
| System (`/system`) | everyone | The web UI's version, the controller's summary (version, uptime, CPU, temperature, memory, disk and addresses) and readiness; for an admin, the host's details, Restart and Forced restart. |
| Change password (`/account/password`) | everyone | The person's own password. |
| Your names (`/account/names`) | everyone | The person's own display and short name; for a Linux account, its names from the operating system, read-only. **Your names** in the header opens it. |
| Your PIN (`/account/pin`) | everyone; linked for Operator and Admin | The person's own kiosk PIN: the current one, then the new one twice. **Your PIN** in the header opens it. |

A Viewer and an Operator see Roof, Health, Settings, History and System in the navigation; System shows them the
controller's summary, without the host's details or the restarts. Opening an admin page (People) without the Admin role
says so, and shows nothing of it. On every page, the sign-in page too, the **mode banner** says when the controller is
not driving the observatory roof as in normal use (for example an emulated HAT), so an emulator or a simulation is never
mistaken for the roof. Before sign-in the banner comes from the controller's anonymous `GET .../RoofControl/Mode`,
which says only how the roof is driven. The sign-in page, with its Stop, is sent at once, and the banner and the
controller's status follow when the controller answers; as on every other page, the browser needs JavaScript to show
them. The pages share one read per `StatusRefreshSeconds`, and when the controller does not answer there is no banner
rather than an old one.

### Roof

The page follows the controller's live status: the hub sends a full status at each change and a heartbeat each second.

<p>
  <img src="images/web/02-roof-phone.jpg" alt="The roof page on a phone" width="240">
  <img src="images/web/02-roof-tablet.jpg" alt="The roof page on a tablet" width="420">
</p>

- **Open, Close and Clear fault** need the Operator role. A Viewer sees them disabled, with
  `Open, Close and Clear fault need the Operator role. Stop is always available.` A button that cannot be used says
  why, for example that the roof is already closed.
- **Open and Close show their state** as the kiosk and the terminal UI do: green while offered, bright green while the
  roof moves their way (`Opening…`, `Closing…`; not pressable), and a neutral grey, never a faded green, while not
  offered (`data-state` is `available`, `running` or `disabled`).
- **The operator lease.** When the controller has a lease (`OperatorLeaseTimeout`), a move started from the page holds
  it, and the page renews it while the roof moves (`Renewing lease (12 s left)`). The page renews it only while its
  live connection is up. When the page closes, or its connection is lost, it stops renewing, and the roof stops when the
  lease runs out ([commissioning C9](commissioning.md#c9-operator-lease-expiry)). After a reconnect it does not renew
  again, and says so:
  `The connection dropped, so this page stopped renewing the operator lease. If the roof is still moving, it stops when the lease runs out.`
- **A stale status.** The status is current only while the hub delivers it. After 3 s without a status or heartbeat,
  the page says `STALE: no status since …. Showing the last known state; Stop still works.`, labels the position and
  the command "last known", and offers no Open or Close. A status read while the live status is not connected is stale
  from the start. Stop still works.
- **Nothing is claimed that the controller has not said.** Before the first status the page says it is connecting
  (`No status yet.`), rather than showing a position.
- **The safety conditions** (telescope park and weather, [docs/safety-service.md](safety-service.md)): a badge in the
  header, `Safety: Safe`, `Unsafe` or `Unknown` (green, red, amber), with the reasons and what the interlock does with
  Open in its tooltip; a safety panel under the roof's state with the reasons, what Unknown means, each source's state
  (`Unsafe: Telescope 'Main' is not parked`) and what Open does; and a Safety row and a row per source in the status
  card. While the interlock blocks Open, Open is not offered and says why.
- **The safety override.** With the interlock in Warn mode (the default) and the conditions not Safe (Unknown
  included), Open asks first, in a panel above Open and Close: the conditions with their reasons, and **Open anyway**
  or **Cancel**. Nothing is sent until Open anyway, which sends Open with the override; the controller logs it with your
  name. Stop, Close and the end of your session withdraw the question. When the conditions changed after the page's
  last status, the controller's refusal asks the same question. Stop stays at the bottom of the page throughout.

![The safety override question on the roof page, with Stop at the bottom](images/web/19-safety-override-desktop.jpg)

<p>
  <img src="images/web/03-roof-opening-phone.jpg" alt="The roof page on a phone while the roof opens: the position Opening and the lease being renewed" width="240">
  <img src="images/web/03-roof-opening-desktop.jpg" alt="The roof page on a desktop while the roof opens" width="520">
</p>

#### The camera

The roof page shows the roof camera, camera 2 on the Blue Iris server, or the cameras in `CameraIds` (up to four). The
browser reads each stream from the web UI (`/camera/{id}/mjpeg`), which relays it from the controller's camera proxy
with the person's session ([Camera proxy](security.md#camera-proxy)), so the page never holds a credential for the
controller or the camera. A stream ends when the person's session ends.

- **Live** only while frames arrive. With no new frame it shows **Stalled**, and **Reconnecting** or **Offline** when
  the stream fails; the last frame stays, greyed, under `No live video — last frame hh:mm:ss`, and the player tries
  again by itself.
- Pause, reconnect, snapshot, record (in the browser) and full screen. Snapshot and completed recording expose an
  explicit download link. Unsupported or failed controls show their own warning while live video remains Live;
  a failed recording stop keeps Stop recording available to retry. Escape exits fullscreen and returns focus to
  its camera control; the permanent roof Stop remains direct and enabled throughout.

![A browser without recording support reports the control failure while video remains live](images/web/14-camera-control-error-desktop.jpg)

The camera is in the web UI only: the terminal interface has none.

#### Alpaca

![The Alpaca panel on a desktop: Alpaca may close the roof, the Stop hold with Allow Alpaca again, the operator lease, the question before one Close is allowed, and a refused Close's alert](images/web/20-alpaca-desktop.jpg)

The roof page's **Alpaca** panel shows what the controller does with Alpaca commands (#220,
[docs/alpaca.md](alpaca.md)), from the same live status. The controller decides everything; the page offers only what
the person's role allows.

- **Which commands are on** (`RoofController:Alpaca:AllowCommands`): `Alpaca commands are off`,
  `Alpaca may close the roof (never open it)` or `Alpaca may open and close the roof`. With commands off the panel is
  that line alone, with any grant or alert.
  The controller's standing warnings are banners at the top of the page, for example
  `Alpaca Close checks no telescope: no telescope is set to block the roof.`
- **The Stop hold.** Every Stop, from any client, sets it (so does the controller's start), except the Alpaca server's
  own AbortSlew; until a person clears it, the controller refuses every Alpaca command. The panel says who set it, and
  an operator's **Allow Alpaca again** clears it (`DELETE api/v4.0/alpaca/hold`, logged with their name).
- **The operator lease.** While an operator or an admin has any page of the web UI open, their session holds the
  operator lease (a heartbeat every 10 s), and while any person holds it the controller refuses Alpaca commands; the
  panel says who holds it. A viewer holds none. Only the person's own input on one of their pages keeps it: a click or
  a tap, a key (not a lone Shift, Ctrl, Alt or Meta), moving to another page, or Stop; scrolling, a timer, a new status
  or a page drawn again never does. While Alpaca commands are on, a lease lapses after
  `RoofController:Lease:OperatorLeaseIdleMinutes` (10 by default) without input. Every page warns in the last minute
  (`Your operator lease lapses in 50 s without input; then Alpaca may move the roof. Touch anything to keep it.`), and
  once it has lapsed says `Alpaca may now move the roof: your operator lease lapsed after no input.`; the heartbeats go
  on, but the controller gives the lease back only with input, so the person's next click or key takes it again.
  Closing the person's last page, signing out and the session ending release it. A page whose browser went away
  without closing it holds the lease until the web UI drops its connection (up to 3 minutes), or the lease idles out.
- **Alerts**, newest first: an Alpaca Close or Open the controller refused, and a client refused as not authorised,
  each with how often, when, and the client the Alpaca server reported. Anyone signed in may **Acknowledge** one.
- **Allowing one Close or Open.** On the alert of a refused command whose every reason a grant of its kind can lift, an
  operator sees **Allow this Close once** or **Allow this Open once** (an admin only, while `RoofSafety:OverrideRole`
  is `Admin`). A Close's grant lifts a telescope not clear of the roof, or whose state is unknown; an Open's also lifts
  a required weather monitor reporting unsafe weather or whose state is unknown, no required weather source, and no
  telescope set to block the roof. It sends nothing: the panel asks first, `Allow one Alpaca Close?` or
  `Allow one Alpaca Open?`, with what the grant lifts (exactly the alert's reasons), the client it was refused for, how
  long it lasts (`RoofController:Alpaca:OverrideWindowMinutes`, 5 by default) and that it never bypasses the fault
  latch, the interlocks, the limits, the motor protections, a person's operator lease or the Stop hold; an Open's
  question adds that once open, the roof stays open if the weather turns, until a client sends a Close.
  **Allow one Close** (or **Allow one Open**) grants it; **Cancel**, and any Stop, withdraw the question without
  sending anything (`No Open was allowed: the question was cancelled.`). The grant is listed with who gave it and the
  time left, and **Revoke** removes it. The next Alpaca command of its kind from any client uses it, once no person
  holds the operator lease. An Open grant and a Close grant are separate, one of each at a time.
- **No Open grant in Block mode.** While the safety interlock is `Block` (`RoofSafety:InterlockMode`), no grant opens
  the roof: **Allow this Open once** is shown disabled, with the controller's reason under the alert, and nothing is
  sent; a question already asked sends nothing once the status says so (`Not sent:` and the reason). A Close's grant is
  unaffected. Should the controller refuse a grant anyway (the interlock changed a moment before), its refusal is said
  under **Command feedback**, in its words.

  ![The Alpaca panel with Alpaca Open and Close on: a refused Open's alert, from a client at a documentation address, and its question, Allow one Alpaca Open?, with what it lifts and that the roof stays open if the weather turns](images/web/21-alpaca-open-desktop.jpg)

  ![In Block mode: the refused Open's Allow this Open once disabled, with the controller's reason under the alert, beside a refused Close's Allow this Close once, which Block never gates](images/web/22-alpaca-open-block-desktop.jpg)

- **Stepping away.** A grant never lifts a person's operator lease, so the person who grants steps away with it: the
  controller ends their lease, in every session of theirs, and every page of the session they granted from says
  `You stepped away from the operator lease: Alpaca may close the roof once in the next 5 min. Click or type on this page to take control back; that cancels the grant.`
  (`may open the roof once` for an Open grant, and, with both of theirs in force, `may open and close the roof once
  each` and `that cancels the grants`). It names only the person's own grants: another person's grant is dropped once
  anyone takes the operator lease, so it is never promised ([Open grants](alpaca.md#open-grants)).
  The click (or key) that sent the grant does not count, nor do the page's renders: the heartbeats go on without input
  and the lease stays released. The person's next click or key on any of their pages takes it back, and taking it back
  drops the grant, as any person taking the lease does. **Read status** can update the roof's position or motion
  independently of the Alpaca lease, Stop hold and grants. The page uses the controller's newest Alpaca capture, so
  a pending read cannot bring back a grant that the page has already seen canceled. With older controllers that
  do not supply an Alpaca capture version, the page keeps the Alpaca state from an intervening update. Once the
  grant is gone (the command that used it decided, or the grant lapsed, revoked or dropped), the next heartbeat
  takes the lease back by itself. Another person's lease is untouched and still refuses.
- A refusal of any of these, and what each did, is said under **Command feedback**.

### Health

![The Health page: the controller is ready, the container's supervisor, and the controller's health checks](images/web/04-health-desktop.jpg)

The top says whether the controller is running and ready, from the controller's readiness and the supervisor's state
(for example a controller the supervisor left stopped after repeated crashes, or held stopped because the relays
cannot be verified off). The health checks are read with the person's session, and show how long they took.

### Settings

![The Settings page: the version, the file, the groups, and the Roof group's settings](images/web/05-settings-desktop.jpg)

The settings come from the controller's catalogue, by group, with each setting's key, value, default and description.
A setting that cannot be changed here says why, as the controller gives it.

- **One change at a time.** **Change** opens an editor for one setting. **Save** checks the value, then shows the
  change for review (`<setting>: <old value> -> <new value>`, with notes such as `[SAFETY-CRITICAL]` or
  `[applies after a restart]`) before anything is sent. A safety-critical change needs
  **Confirm and send**.
- **Secrets are never shown.** A secret shows only whether it is set. It is typed twice, and a group's secrets are set
  and cleared together: the camera's user name and password are asked for in one editor
  (`User name and Password are set and cleared together.`), and **Clear secret** clears both. **Change** is always a
  change, even with the value already set, so the answer never shows whether a guess was right.
- **When the controller refuses a change**, the page shows its reason, for example the camera server rule below. When
  another admin changed the settings in the meantime (a version conflict), the page reads them again and asks to check
  them before trying again.
- **After a change** the page says `Saved (settings version N).` and reads the settings again. When that read fails,
  the change still stands: the page says so, and that it shows the settings from before the change until it is
  reloaded.
- **Hand edits.** A change made to the settings file by hand is shown with its changes, to apply (or confirm and apply)
  or discard ([Hand edits](security.md#hand-edits)).

**Moving the camera proxy to another server.** The camera's credentials stay with the server they were set for
([Secrets](security.md#secrets)): while the user or password is set, the controller refuses a change of
`BlueIris:BaseUrl` to another server. To move it:

1. **Clear secret** on the camera's user name or password (both are cleared).
2. **Change** `BlueIris:BaseUrl` to the new server.
3. **Change** the user name or password, and type both for the new server.

### History

![The History page: the roof commands, newest first, with who sent each, the result, the roof afterwards and where it came from](images/web/17-history-desktop.jpg)

The roof command history (#206), as the controller records it: each Open, Close, Stop and Clear fault, accepted or
refused (with the controller's code), and each refused lease renewal. Each row says when (UTC), who sent it and how
they signed in, the result, the roof's position afterwards, and the program and address it came from: for a command sent
from the web UI, the address of the person's browser, which the web UI names to the controller in `X-Forwarded-For`
([The command history](security.md#the-command-history)). An admin reads everyone's commands and may give a person's or
key's name (whoever is named so now); anyone else reads only their own, matched by their identifier, never by name. An
Open sent while the [safety conditions](safety-service.md) were not safe says so, such as
`Accepted (safety override, conditions unsafe)`, and one the safety interlock refused shows its code, such as
`Refused [SafetyOverrideRequired]`. With the interlock off and no safety source configured, an accepted Open is plain
`Accepted`: the conditions are always unknown there, so saying so tells nothing. **From** and **To** pick whole UTC
days. Newer and Older page through it, 25 at a time. The controller keeps commands for 90 days, up to 10,000, and the
page says when it keeps them in memory only.

### People

![The People page: people, with their names, roles, login type and last sign-in, and the API keys and sessions tabs](images/web/06-people-desktop.jpg)

An admin adds people and sets their role, password and [kiosk](kiosk.md) PIN, adds and rotates API keys, and ends sessions
([Managing people, keys and sessions](security.md#managing-people-keys-and-sessions)). A new key's secret is shown
once, as it is created; neither the page nor the controller shows it again.

An API key's role may also be one of the two Alpaca accounts' (#220, [docs/alpaca.md](alpaca.md)): the
**External Alpaca account (RoofAlpacaCommander)**, the key Alpaca clients send through the Alpaca server to close the
roof, and to open it under `OpenAndClose`, while Alpaca commands are on, and the **Alpaca server's own account (RoofAlpacaServer)**. A person never has
these roles, and neither is ever a kiosk's key: choosing one clears and disables **A kiosk's key**. The key list names
the role.

**PIN** sets or replaces a person's [kiosk](kiosk.md) PIN, and **Remove PIN** removes it (or their temporary
commissioning PIN), each with the PIN's own endpoint (`PUT` and `DELETE Identity/Users/{name}/Pin`): the page never
sends the person's role with it, so a role another admin has just changed stands. Either ends the person's PIN
sessions, at every kiosk; their password sessions stay open, and so does the admin's own. Without a PIN, a person
cannot unlock a kiosk until an admin gives them a new one.

Each person's row shows their **display name** (a friendly name, up to 64 characters) and **short name** (up to 16, for
narrow places such as the kiosk), both optional; how they sign in (**Login**: `local` for a person in the controller's
identity store); and their **last sign-in**, with a password or a PIN (`none recorded` until they sign in after the
controller began recording it). An admin gives the names when adding a person, or with **Names**; an empty name is
removed, and a name change ends no session. The **Linux users** tab shows each enrolled account's last sign-in too, and
its full name from the operating system (its GECOS field, as the controller recorded it at the last sign-in), read-only:
a Linux account's names are changed on the controller's machine, not here.

### System

![The System page: the web UI's version, the controller's summary, the host's details, Restart, and Forced restart](images/web/07-system-desktop.jpg)

Every role sees the web UI's own version (**Web UI version**) and the **controller's summary** (`GET System/Summary`):
its version; **Web UI**, where people reach the web UI; its uptime, the machine's uptime, CPU use, load and
temperature, memory and the disk it keeps its data on; and the host's addresses. The installer and the deploy script
record the web UI's URLs at each deploy, from the host's LAN addresses, the web UI's published port and its scheme
(for example `https://192.0.2.10:8088/`). When the web UI is published only on the controller's machine (a rig not
open to the network) it says `only on the controller's machine`, and when the deployment did not record them it says
the address is not known. A container's own address is never given as where to reach the web UI: when only that is
known, **Addresses** says it is the container's, which the network does not reach. A value the controller could not
read says `unavailable`; when the controller cannot be reached the page says `Controller unreachable.`, and
**Refresh** reads it again. An admin also sees:

- **Host details**: the application, host, operating system, runtime, start time and the controller process's memory
  and CPU (`GET System/info` and `metrics`).
- **Restart the controller** asks first (`Restart the controller? It stops the roof first, and does not answer until it has started again.`).
  The controller stops the roof, verifies the stop, and exits; the supervisor starts it again. A restart that would
  load a pending hand edit shows it, and needs confirming when it is safety-critical.
- **Forced restart** is for a controller that does not answer, so cannot restart itself. The web UI asks the container's
  supervisor to kill the controller and start it again
  ([The container's application processes](deployment.md#the-containers-application-processes)). A kill does not stop the roof by
  itself: the supervisor turns the relays off right after it, and starts the controller again only once they are
  verified off (otherwise it holds it stopped, and the page says so; once the hold has ended, it says the restart was
  held). The page says to use the stop control at the roof
  if the roof is moving. To send it, type `restart`.

### Your names

![Your names: the display name and short name, with their rules](images/web/16-names-desktop.jpg)

**Your names** in the header opens the person's own names: a **display name** (a friendly name, up to 64 characters)
and a **short name** (up to 16, for narrow places such as the kiosk). Leave one empty to remove it; saving ends no
session (`POST Auth/Names`). Names are changed only where there is a keyboard: here and in the terminal's Setup page;
the kiosk shows them but does not change them, and a PIN session cannot. An admin changes anyone's on the People page.
A Linux account's names come from the operating system (its full name and its user name), so the page shows them
read-only and says to change the full name on the controller's machine.

### Your PIN

![Your PIN: the current PIN, the new PIN and the new PIN again, all empty, with what changing it ends](images/web/18-pin-desktop.jpg)

**Your PIN** in the header (for operators and admins: only they have a PIN) opens the person's own kiosk PIN
(`POST Auth/Pin/Change`). They type the **current PIN**, then the **new PIN** twice: four digits, not the reserved
temporary PIN and not the current one. The page checks that before sending anything; the controller always checks the
current PIN, and a wrong one counts towards the same lockout as unlocking a kiosk with it, so after too many the PIN is
locked for a while, here and at every kiosk (Stop still works). Every PIN field is emptied after each change, right or
wrong. A change keeps this session, and the person's other password sessions, open, and ends their PIN sessions at
every kiosk. When the controller's answer never comes, the page cannot tell whether the PIN changed, and says so:
unlocking a kiosk with the new one finds out.

A person without a PIN is told that an admin gives the first one (**PIN** on the People page); a viewer, that only
operators and admins have one; and a Linux account, that it has no PIN of its own here (the kiosk's commissioned PIN
is changed at a kiosk, after unlocking with it). The kiosk changes a PIN on its PIN pad too ([kiosk](kiosk.md)).

## Stop

**Stop roof** is on every page, the sign-in page too, in a bar fixed to the bottom of the screen. It is never
disabled, needs no role and no PIN, and uses the same words as every other client. The page keeps room for the bar at
its end, so the bar never covers the end of a page. It is a dim red while there is nothing to stop, and bright red
while the page's newest status, live or last known, shows the roof moving. That holds on every signed-in page, not
only the Roof page: the layout carries the state (its `data-roof-motion` marker, read by the stylesheet alone, so
Stop's own script is unchanged). The sign-in page, and a page opened without a session, are sent no roof status and
keep the dim red. Only the colour changes.

- The Stop bar is outside the live page. `wwwroot/js/stop.js` posts it (`POST /stop`) with `fetch` and shows the
  answer next to the button, so Stop works while the page's live connection is down. Without the script, the browser
  posts the form itself and shows the answer as a page.
- The web UI sends Stop to the controller with the person's session. With `StopKeyFile`, it sends its own key as well,
  naming the person (`X-On-Behalf-Of`), so Stop still works when their session has ended at the controller (a Viewer
  key is enough).
- **The Stop pass.** With `StopKeyFile`, signing in also gives the browser a Stop pass: a second cookie,
  `hvo.roof.web.stop`, that the browser sends only with `POST /stop` (HttpOnly, `SameSite=Strict`, path `/stop`). It
  holds the person's name, role and session, protected by the same keys as the sign-in cookie, and no controller token.
  Once their session has ended and the sign-in cookie has gone (the page went to the sign-in page), Stop from any of
  their pages, the sign-in page too, is sent with the Stop key on their behalf until the pass runs out:
  `StopAfterSessionHours` (12 by default) after the session would have expired. Signing out removes it at once; signing
  in again replaces it. While Stop outlasts the session, a page whose session has ended says `Stop still works.`;
  otherwise it says Stop may be refused until the person signs in again. The pass cannot tell an expired session from
  one an admin ended, so a removed person's browser can still send Stop until it runs out
  ([security.md](security.md#web-ui) says how to end every pass at once).
- A page that was signed out when it loaded, in a browser without a Stop pass, sends no credential: the controller then
  decides, with `RoofControllerSecurity:AllowAnonymousStop`.
- **Limit.** Each person may send 30 Stops at once, then one more every 250 ms (four a second). A person is counted by
  their session (from a Stop pass too); signed-out pages are counted together by address, a public IPv6 address by its
  /64. A post without the page's token is refused before it is counted, so others at the same address (behind a proxy
  or NAT) cannot use up a signed-in person's Stops. A person pressing Stop over and over never reaches it; past it, the
  answer is
  `Stop failed: Too many Stops were sent in a short time. Wait a moment, then press Stop again. Use the stop control at the roof.`
  (429), and the web UI does not ask the controller. The controller itself never limits Stop.
- The answer preserves the controller/client's actual evidence. Verified read-back says
  `Stop acknowledged. Relay register verified de-energized.`; it proves the register, never physical contacts.
  A successful response with missing or Unknown verification, including an unreadable HTTP 200 body, keeps the
  generic acknowledgement that says verification is unavailable. Both use the same `Acknowledged` classification;
  the page never derives a verification claim from that enum. Unverified and failed outcomes keep their shared
  wording and `Use the stop control at the roof.` guidance. The page waits up to 25 s for the answer.
- **The reconnect dialog.** When a page loses its live connection, a dialog covers it, and it has its own **Stop roof**
  (`Stop still works while this page is disconnected.`). When the web UI cannot be reached, it says
  `Stop failed: The web UI could not be reached. Use the stop control at the roof.`
  ([commissioning C15](commissioning.md#c15-stop-from-the-web-uis-reconnect-dialog)). Stop is visible without scrolling,
  including short landscape views. The state explanation and longer answers have their own keyboard-scrollable
  areas; Tab reaches them without hiding Stop.

![Reconnect Stop remains visible in a real 568×320 viewport after an emulated-controller acknowledgement](images/web/15-reconnect-landscape.jpg)

## Settings

The web UI's settings are the `RoofWeb` section, from the environment (`RoofWeb__*`) in the container. The supervisor
passes the web UI these and nothing else of the controller's settings
([The web UI's user and settings](deployment.md#the-web-uis-user-and-settings)).

| Setting | Default | Meaning |
|---------|---------|---------|
| `Urls` | `http://+:8088` | Where the web UI listens, as URLs separated by semicolons. |
| `ControllerUrl` | `http://localhost:8080` | The controller's API, over the container's loopback. |
| `Certificate:Path`, `Certificate:PasswordFile` | the controller's | The certificate for an `https://` URL (a `.pfx` file), and a file with its password. |
| `SupervisorStatePath` | none | The supervisor's state file (`supervisor.json`). Without it, the pages say there is no supervisor. |
| `SupervisorControlPath` | none | The supervisor's control directory, where a forced restart is asked for. |
| `StatusRefreshSeconds` | `2` | How often the pages check the controller's readiness and the supervisor's state, from 1 to 60. |
| `StopKeyFile` | none | A file with the web UI's own API key for Stop (a Viewer key is enough). None: Stop uses the person's session alone. In the container, point it at a Viewer key's file in the secrets directory, such as `/run/secrets/RoofControllerSecurity__ApiKeys__2__Key`; the supervisor gives the web UI a private copy ([The web UI's user and settings](deployment.md#the-web-uis-user-and-settings)). |
| `StopAfterSessionHours` | `12` | With `StopKeyFile`: how long, in hours after a person's session would have expired, their browser's Stop pass still sends Stop ([Stop](#stop)), from 0 to 168. 0: only until the session would have expired. |
| `AllowedOrigins` | none | Origins, besides the web UI's own, that may post its forms and open its live connection, for example `https://roof.example.org` behind a proxy. Scheme, host and port only. |
| `DataProtectionPath` | none; in the container `/var/lib/hvo-roof-web/keys` | A directory for the keys that protect the sign-in cookie and the forms, so they survive a restart. None: the keys are in memory, and everyone signs in again after the web UI restarts. In the container the supervisor gives it a directory only the web UI can read, which lasts as long as the container: a redeploy signs everyone out. |
| `SignInAttemptsPerMinute` | `10` | Sign-in attempts accepted from one address a minute, from 1 to 1000. |
| `CameraIds` | camera 2 | The cameras the roof page shows, by their number on the camera server (1 to 99), at most 4: for example `RoofWeb__CameraIds__0=2`. |

The web UI checks its settings at start, and an invalid one stops it with
`The roof controller's web UI did not start: ...`.

Every answer carries `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` and `Referrer-Policy: same-origin`.
Every form post (sign-in, sign-out, Stop) and the live connection must come from the web UI's own pages or an
`AllowedOrigins` origin; anything else is refused with 403 `origin_not_allowed`.


## Design and secondary workflows

The same responsive panels cover settings groups, private multipart inputs, safety reviews and pending hand edits;
people, roles, passwords, kiosk PINs, managed keys, one-time key values, sessions and Linux role/access editors;
personal scoped keys; readiness and restart reviews; password changes; denied and unknown addresses; and reconnect
or circuit errors. These remain controller-backed workflows. A camera image never establishes roof position or
command success.

![A private person editor with empty synthetic fields](images/web/09-person-editor-desktop.jpg)
![Settings safety review before sending](images/web/08-setting-review-desktop.jpg)
![Personal API key scope and lifetime controls](images/web/12-personal-keys-desktop.jpg)

## Tests

Nothing here needs the Pi, the HAT or the roof.

- **Pages** are rendered with bUnit against a fake controller (`tests/HVO.RoofControllerV4.RPi.Tests/Web`): what each
  role is offered, the stale view, the lease, settings changes, secrets and refusals, people and keys, restart and
  forced restart, and the web UI's host (sign-in, the cookie, the origin check, the headers and Stop). The Alpaca panel
  and the operator lease run against the controller's own Alpaca command state in process: the hold, grants (sent only
  after the question, with exactly the alert's reasons, and of the refused command's kind), alerts, the lease taken by
  the first page and released by the last, input from the person's actions only, an idle lease not taken again without
  input, and a grant that steps the person away until their next click (`WebAlpacaBrowserTests` checks that last in
  Chromium too, for a Close and an Open grant, and an Open grant disabled with its reason in Block mode). Open grants
  run with Alpaca Open and Close on, and Block mode with the safety interlock set to `Block` (or turned to it at run
  time, for a refusal the page's status did not foresee).
- **Browser tests** (`TestCategory=Browser`, `tests/HVO.RoofControllerV4.RPi.Tests/Browser`) run the web UI in
  Chromium against the whole controller and the emulated roof, on phones over HTTPS, and on tablets (upright and
  sideways) and a desktop window over HTTP: sign-in, the session cookie, a session that expires while its page is open,
  another origin's form posts and live connection refused, Stop in view and uncovered on every page and stopping the
  roof, what each role is offered, the stale status, the camera stalling and going offline, the lease when the page
  closes or loses its connection (commissioning C9), the reconnect dialog's Stop (commissioning C15), and that every
  button a person taps is at least 48 x 48 CSS pixels and 8 CSS pixels from its neighbours (`WebTouchTargetBrowserTests`).
  `WebRedesignBrowserTests` additionally exercises every settings editor and People panel at 320px and desktop,
  keyboard error association/cancel, both acknowledgement messages, red focus and native-fullscreen Stop.
  `build/check-web-publish.py` checks actual shipped CSS, fingerprint mappings, icon fonts and notices; image CI also
  fetches these from the published Web process. CI keeps the screenshots and a failed test's trace with the results. From `src/`, build the tests, install Chromium
  once from the same build (`playwright.ps1` is in the output of the configuration built, here `Release`; leave out
  `--with-deps` when its system libraries are installed), and run them:

  ```bash
  dotnet build ../tests/HVO.RoofControllerV4.RPi.Tests -c Release
  pwsh ../tests/HVO.RoofControllerV4.RPi.Tests/bin/Release/net10.0/playwright.ps1 install --with-deps chromium
  dotnet test ../tests/HVO.RoofControllerV4.RPi.Tests -c Release --no-build --filter TestCategory=Browser
  ```

- **The screenshots** above come from `WebScreenshotTests`, which signs in as an admin against the emulated roof and
  camera and visits every page on a phone, a tablet and a desktop. It checks that no page scrolls sideways and that no
  page holds a key or a password; the key panel is never opened, the controller's host name is masked, and the
  controller is given a documentation address (`192.0.2.10`) for the web UI and the host, checked before the System
  page is captured, so no address of the machine the tests run on is published. To refresh
  them, from `src/`:

  ```bash
  WEB_SCREENS_OUT="$PWD/../docs/images/web" dotnet test ../tests/HVO.RoofControllerV4.RPi.Tests -c Release \
    --filter "TestCategory=Browser&FullyQualifiedName~WebScreenshotTests"
  ```

## Opt-in Linux and Roof Controller accounts

When the controller enables provider accounts, the sign-in form offers an **Account type**:
**Roof Controller account** or **Linux account**. Choose the provider explicitly; equal names
in the two providers refer to separate people. Passwords still pass through the shared Client
API. Refused Linux credentials never fall back to a Roof Controller account.

![Provider sign-in on the controlled emulator website, with the account-type selector and empty credential fields](images/web/13-provider-signin-desktop.jpg)

The **My API keys** page appears only when provider accounts are enabled. A signed-in person
can create an expiring automation key with selected scopes, list their own keys, and revoke
them. The key value is returned only at creation. Scope and ownership checks run in the
controller API in addition to the person's current role.

![My API keys on the controlled emulator website, showing scopes and expiry inputs without a secret](images/web/12-personal-keys-desktop.jpg)

These screenshots are regenerated by `WebScreenshotTests.EnrolledLinuxAccess_IsCapturedWithoutCredentials`,
using the actual Web process, emulated HAT and synthetic identities: before entering credentials and with no one-time
secret present. The separate [provider browser acceptance script](../tests/auth-integration/run_browser.py) checks
Linux and Roof Controller sign-in, roles, scoped-key access and revocation in its isolated guest workflow.

Existing sign-in remains the default when provider accounts are disabled. Kiosk PIN, device
credentials, and the existing Stop behavior are unchanged. A Linux password is managed by the
Linux host; the website does not change it.

See [Authentication and interface rights](authentication-interfaces.md) for verified local Linux identity, enrolled Linux users, virtual passwords, kiosk PIN restrictions and first-install setup-user selection.

![Linux users and controller access in the web People page](images/web/10-linux-users-desktop.jpg)

### Finding the installed version

The footer shows the running **Web UI version**, including build identification. Everyone signed in can read **System** for the separately labelled, last-read controller version and summary; administrators see the host's details too. The local web version remains visible if the controller request fails; Refresh discards previous controller information before rereading.
