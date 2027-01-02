# SCUM Quest Editor

Tool for creating custom quests in the video game SCUM.

Requires the .NET 10 runtime https://dotnet.microsoft.com/en-us/download

Install the tool in a regular folder (for example somewhere under your user profile), not in a system folder like Program Files.  
The built-in updater replaces files directly in the installation directory, which needs write access there.

A lot of the safeties have been turned off and limits disabled.  
This means it's possible to create quests that don't conform to the standards set out in the documentation.  
It's up to the end user to know these limits.  

The documentation in question:
https://docs.google.com/document/d/1B1qooypdebE2xvJ33cb-BIH5MEEsvi9w4v-vrgcYO1k

This tool is provided as-is with no warranty.

This is an unofficial, community made tool not associated with gamepires or the scum development team.  
It is free for non-commercial use. 

https://github.com/ntoff/SCUMQuestEditor is the only "official" place to get this tool.

You can customize the default file saving format  
Available placeholders:
* {tier} - Quest tier (1, 2, 3, 4)
* {trader} - Trader code (AR, BK, BA, BT, DC, GG, HM, HT, MH, MC)
* {title} - Quest title with spaces replaced by underscores
* {type} - Quest type (Eliminate, Fetch, Interact, Mixed)


Includes "open with" support and support for opening quest files by dragging them onto the main window.  
It attempts to do some basic validation by making sure certain elements aren't missing or empty but doesn't perform full json validation  

# Updates

Includes an auto update checker (opt-in) and a data file updater. The data file updater is manual only.  
Occasionally the data files will be updated to include new game items or remove old ones without an update  
to the main program. In these cases you can use the data file update option to download just the data files.

# Privacy

This tool does not collect user information or usage statistics. It does include the option to check for updates which then reaches out
to github to check against the latest version tag. When an update is available, the tool can also download and install the release zip
directly from github using the bundled updater program. Checking for updates is normally user driven; an optional setting (disabled by
default) can check for updates automatically on startup, but nothing is ever downloaded or installed without the user explicitly
confirming. The bundled updater is locked to this project's repository: it only accepts https download URLs from
ntoff/SCUMQuestEditor on github and verifies the SHA-256 digest of every release zip before installing it.
See github's privacy policies for the data they would collect during such an action.