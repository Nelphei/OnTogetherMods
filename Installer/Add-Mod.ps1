<#
.SYNOPSIS
    Installs On-Together mods from Thunderstore links, straight into the game folder.

.DESCRIPTION
    For players who'd rather not use a mod manager. Give it one or more Thunderstore links
    and it downloads each mod, plus the mods it needs (and BepInEx itself if the game
    doesn't have it yet), and puts the files where BepInEx looks for them:
    <game>\BepInEx\plugins\<Team-Mod>\ and so on, by the same rules r2modman follows.

    Before anything is installed it takes a quick look inside each mod's code and says what
    it can reach: the internet, other programs, Windows itself, files, and so on. If something
    is worth knowing about (the lines marked !), it asks before installing. Mods are programs,
    and this look can't promise that one is safe: it only shows what to ask questions about.

    Run it again with the same link to update a mod. A mod that's already at the newest
    version is left alone, and so are your settings in BepInEx\config.

    From a command prompt in this folder:
        Add-Mod https://thunderstore.io/c/on-together/p/Awe/Dawn/
        Add-Mod Awe-Dawn SoapieScripts-Room_Hop
        Add-Mod https://thunderstore.io/c/on-together/p/Awe/Dawn/v/0.1.0/
        Add-Mod Awe-Dawn -LookOnly      look inside, install nothing
        Add-Mod -List                   what's in the game
        Add-Mod -Update                 newest version of every Thunderstore mod in the game
        Add-Mod -UpdateAll              the same, and mods put in by hand too, where they are
        Add-Mod -Remove Awe-Dawn        take a mod out (its settings are kept)
    Double-clicking Add-Mod.cmd asks for the links instead. Double-clicking Update-Mods.cmd
    runs Add-Mod -UpdateAll.

    A mod can be named by:
      - its Thunderstore page       https://thunderstore.io/c/on-together/p/Awe/Dawn/
      - one version's page          https://thunderstore.io/c/on-together/p/Awe/Dawn/v/0.1.0/
      - its download link, or its "Install with Mod Manager" link
      - Team-Mod or Team-Mod-1.2.3  Awe-Dawn

    Live Swap isn't on Thunderstore (they don't allow it), so it comes from the SoapieScripts
    GitHub releases: Add-Mod SoapieScripts-Live_Swap, or its GitHub release link. -Update and
    -UpdateAll update it from there too.

    -List, -Update and -Remove only deal with mods that came from Thunderstore (a Team-Mod
    folder with the mod's manifest.json in it). Mods put in the game another way are left alone,
    except by -UpdateAll: it finds each one's plugin on Thunderstore (by name, then by the plugin's
    id inside the DLL) and puts the newer version where the old one is, in the same folder.

.PARAMETER Mods
    The links (or Team-Mod names) of the mods to install, or with -Remove, to take out.
.PARAMETER List
    Show the mods in the game.
.PARAMETER Update
    Install the newest version of every Thunderstore mod in the game.
.PARAMETER UpdateAll
    Like -Update, and also update the mods put in the game another way (by hand, unzipped from
    a download, or by a build), each in the folder it's in. A mod that Thunderstore doesn't have,
    or has only an older version of, is left as it is.
.PARAMETER Remove
    Take the named mods out of the game. With -Force, also one that another mod needs.
.PARAMETER LookOnly
    Download the mods and look inside them, but install nothing.
.PARAMETER Yes
    Don't ask before installing a mod whose look turned something up.
.PARAMETER Force
    Install a mod again that's already there at that version, and install a mod that
    Thunderstore doesn't list for On-Together.
.PARAMETER GameDir
    The game's folder (the one with OnTogether.exe), if Steam can't tell where it is.
#>
param(
    [Parameter(Position = 0, ValueFromRemainingArguments = $true)]
    [string[]]$Mods = @(),
    [switch]$List,
    [switch]$Update,
    [switch]$UpdateAll,
    [switch]$Remove,
    [switch]$LookOnly,
    [switch]$Yes,
    [switch]$Force,
    [string]$GameDir = ''
)

$ErrorActionPreference = 'Stop'

$Community  = 'on-together'
$SteamAppId = '3707400'
$Api        = 'https://thunderstore.io/api/experimental/package'
$Agent      = 'OnTogether-Add-Mod'
$LoaderName = 'BepInEx-BepInExPack'
$LoaderRoot = 'BepInExPack'                  # the folder in BepInExPack's zip that goes in the game folder
$LoaderFile = 'BepInEx\core\BepInEx.dll'     # there = the game has BepInEx
$Code       = 0                              # what the script ends with: 0 = fine
$InPlace    = @{}                            # -UpdateAll: Team-Mod in small letters -> the mod put in by hand (Find-HandPut)
$Downloaded = @{}                            # Team-Mod-version -> its unzipped folder, so nothing is downloaded twice
$Releases   = 'https://api.github.com/repos/Nelphei/OnTogetherMods/releases?per_page=100'
$GitHubReleases = $null                      # GitHub's answer, read once (Get-GitHubPackage)

# Our mods that only come from GitHub (Thunderstore doesn't allow them): package name -> the
# start of its release tags (LiveSwap-v0.1.0). Each release carries the same zip a Thunderstore
# upload would (Team-Mod-1.2.3.zip, made by pack.py), so it installs like any other package.
$GitHubOnly = [ordered]@{
    'SoapieScripts-Live_Swap' = 'LiveSwap'
}

# Where On-Together's install rules (Thunderstore's ecosystem schema, which r2modman follows)
# put a package's files. All but config get a subfolder per package.
$Routes = [ordered]@{
    plugins  = 'BepInEx\plugins'
    core     = 'BepInEx\core'
    patchers = 'BepInEx\patchers'
    monomod  = 'BepInEx\monomod'
    config   = 'BepInEx\config'
}

function Say([string]$Text, [string]$Color = 'Gray') { Write-Host $Text -ForegroundColor $Color }

function Get-Text([string]$Url) {
    $web = New-Object Net.WebClient
    try {
        $web.Headers['User-Agent'] = $Agent
        $web.Encoding = [Text.Encoding]::UTF8
        return $web.DownloadString($Url)
    } finally { $web.Dispose() }
}

function Get-File([string]$Url, [string]$Path) {
    $web = New-Object Net.WebClient
    try {
        $web.Headers['User-Agent'] = $Agent
        $web.DownloadFile($Url, $Path)
    } finally { $web.Dispose() }
}

# Thunderstore's answer, or nothing if it says there's no such page.
function Get-Json([string]$Url) {
    try { $text = Get-Text $Url }
    catch {
        $problem = $_.Exception
        while ($problem -and -not ($problem -is [Net.WebException])) { $problem = $problem.InnerException }
        if ($problem -and $problem.Response -and [int]$problem.Response.StatusCode -eq 404) { return $null }
        if ($problem) { throw "Couldn't reach Thunderstore ($($problem.Message))" }
        throw
    }
    return ($text | ConvertFrom-Json)
}

function Show-Name($Package) {
    if ($Package.full_name -eq $LoaderName) { return 'BepInEx' }
    return ($Package.name -replace '_', ' ')
}

function Copy-Tree([string]$From, [string]$To, [bool]$KeepExisting = $false) {
    New-Item -ItemType Directory -Force -Path $To | Out-Null
    foreach ($item in Get-ChildItem -LiteralPath $From -Force) {
        $target = Join-Path $To $item.Name
        if ($item.PSIsContainer) { Copy-Tree $item.FullName $target $KeepExisting }
        elseif (-not ($KeepExisting -and (Test-Path -LiteralPath $target))) {
            Copy-Item -LiteralPath $item.FullName -Destination $target -Force
        }
    }
}

# ---------- Which mod a link means ----------

# Team, mod and (if the link names one) version. Team names may have dashes in them,
# so Team-Mod-1.2.3 is read from the right, like Thunderstore does.
function Read-ModRef([string]$Text) {
    $t = $Text.Trim().Trim('"', "'")
    $team = $null; $name = $null; $version = $null
    $site = '^(?:https?://)?(?:[\w-]+\.)*thunderstore\.io'
    $part = '([^/?#]+)'

    if ($t -match "$site/c/[^/]+/p/$part/$part(?:/v/$part)?") { $team = $Matches[1]; $name = $Matches[2]; $version = $Matches[3] }
    elseif ($t -match "$site/package/download/$part/$part/$part") { $team = $Matches[1]; $name = $Matches[2]; $version = $Matches[3] }
    elseif ($t -match "$site/package/$part/$part(?:/$part)?") { $team = $Matches[1]; $name = $Matches[2]; $version = $Matches[3] }
    elseif ($t -match "^ror2mm://v1/install/[^/]+/$part/$part/$part") { $team = $Matches[1]; $name = $Matches[2]; $version = $Matches[3] }
    elseif ($t -match '^(?:https?://)?(?:www\.)?github\.com/Nelphei/OnTogetherMods/releases/(?:tag|download)/([A-Za-z]+)-v(\d+\.\d+\.\d+)') {
        # One of our GitHub releases: only the GitHub-only mods install from there.
        $prefix = $Matches[1]; $version = $Matches[2]
        $full = @($GitHubOnly.Keys | Where-Object { $GitHubOnly[$_] -eq $prefix })[0]
        if (-not $full) { throw "$prefix is on Thunderstore: use its Thunderstore link instead, like https://thunderstore.io/c/$Community/p/SoapieScripts/Photo_Mode/" }
        $team, $name = $full -split '-', 2
    }
    elseif ($t -notmatch '[/\\:]') {
        $parts = @($t.Split('-'))
        if ($parts.Count -ge 3 -and $parts[-1] -match '^\d+\.\d+\.\d+$') {
            $version = $parts[-1]
            $parts = @($parts[0..($parts.Count - 2)])
        }
        if ($parts.Count -ge 2) {
            $name = $parts[-1]
            $team = ($parts[0..($parts.Count - 2)] -join '-')
        }
    }

    if ($version -and $version -notmatch '^\d+\.\d+\.\d+$') { $version = $null }   # /versions/, /wiki/ and so on
    if (-not $team -or -not $name -or $team.Contains('..') -or
        $team -notmatch '^[A-Za-z0-9_][A-Za-z0-9_.\-]*$' -or $name -notmatch '^[A-Za-z0-9_]+$') {
        throw "Can't tell which mod this is: $Text`nUse the link of a mod's Thunderstore page, like https://thunderstore.io/c/$Community/p/Awe/Dawn/"
    }
    return [pscustomobject]@{ Team = $team; Name = $name; Version = $version }
}

# ---------- The game ----------

function Find-GameDir {
    $steam = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { return $null }
    # Steam's own list first: it spells the folders properly (the registry's path is all small letters).
    $libraries = @()
    $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path -LiteralPath $vdf) {
        foreach ($m in [regex]::Matches([IO.File]::ReadAllText($vdf), '"path"\s+"([^"]+)"')) {
            $libraries += $m.Groups[1].Value.Replace('\\', '\')
        }
    }
    $libraries += $steam
    foreach ($library in $libraries) {
        $acf = Join-Path $library "steamapps\appmanifest_$SteamAppId.acf"
        if (-not (Test-Path -LiteralPath $acf)) { continue }
        $folder = 'On-Together'
        if ([IO.File]::ReadAllText($acf) -match '"installdir"\s+"([^"]+)"') { $folder = $Matches[1] }
        $install = Join-Path $library "steamapps\common\$folder"
        if (-not (Test-Path -LiteralPath $install)) { continue }
        # The game itself sits one folder down (On-Together\On-Together).
        $places = @($install) + @(Get-ChildItem -LiteralPath $install -Directory | ForEach-Object { $_.FullName })
        foreach ($place in $places) {
            if (Test-Path -LiteralPath (Join-Path $place 'UnityPlayer.dll')) { return [IO.Path]::GetFullPath($place) }
        }
    }
    return $null
}

# Only the game in this folder counts (a copy somewhere else can keep running).
function Test-GameRunning {
    foreach ($process in Get-Process -Name 'OnTogether', 'On-Together' -ErrorAction SilentlyContinue) {
        $path = $null
        try { $path = $process.Path } catch { }
        if (-not $path -or $path.StartsWith("$GameDir\", [StringComparison]::OrdinalIgnoreCase)) { return $true }
    }
    return $false
}

# ---------- What's in the game already ----------

function Test-Installed([string]$Name) {
    if ($Name -eq $LoaderName) { return (Test-Path -LiteralPath (Join-Path $GameDir $LoaderFile)) }
    if ($InPlace.ContainsKey($Name.ToLowerInvariant())) { return $true }
    foreach ($key in $Routes.Keys) {
        if ($key -eq 'config') { continue }
        if (Test-Path -LiteralPath (Join-Path $GameDir (Join-Path $Routes[$key] $Name))) { return $true }
    }
    return $false
}

# From the manifest.json every Thunderstore package carries, which lands in the plugins folder.
# A mod put in by hand: its plugin's own version.
function Get-InstalledVersion([string]$Name) {
    $hand = $InPlace[$Name.ToLowerInvariant()]
    if ($hand) { return $hand.Version }
    $manifest = Join-Path $GameDir (Join-Path $Routes.plugins (Join-Path $Name 'manifest.json'))
    if (-not (Test-Path -LiteralPath $manifest)) { return $null }
    try { return [string]([IO.File]::ReadAllText($manifest) | ConvertFrom-Json).version_number }
    catch { return $null }
}

function Test-Older([string]$Have, [string]$Need) {
    if (-not $Need) { return $false }
    try { return ((Get-FullVersion $Have) -lt (Get-FullVersion $Need)) }
    catch { return ($Have -ne $Need) }
}

# 1.2 and 1.2.0.0 are the same version ([version] alone puts 1.2 first).
function Get-FullVersion([string]$Text) {
    $v = [version]$Text
    return New-Object Version $v.Major, $v.Minor, ([Math]::Max($v.Build, 0)), ([Math]::Max($v.Revision, 0))
}

# The mods that came from Thunderstore: a Team-Mod folder in plugins holding that mod's
# manifest.json (put there by this script, or copied out of a mod manager).
function Get-InstalledMods {
    $found = @()
    $plugins = Join-Path $GameDir $Routes.plugins
    if (-not (Test-Path -LiteralPath $plugins)) { return ,$found }
    foreach ($folder in Get-ChildItem -LiteralPath $plugins -Directory | Sort-Object Name) {
        $manifest = Join-Path $folder.FullName 'manifest.json'
        if (-not (Test-Path -LiteralPath $manifest)) { continue }
        try {
            $ref = Read-ModRef $folder.Name
            $data = [IO.File]::ReadAllText($manifest) | ConvertFrom-Json
        } catch { continue }
        if ($ref.Version -or "$($data.name)" -ne $ref.Name) { continue }
        $found += [pscustomobject]@{
            FullName     = $folder.Name
            Name         = $ref.Name
            Version      = "$($data.version_number)"
            Dependencies = @($data.dependencies | Where-Object { $_ })
        }
    }
    return ,$found
}

# ---------- Installing a package ----------

function Get-Unzipped($Item, [string]$Temp) {
    $name = $Item.Package.full_name
    $key = "$name-$($Item.Version.version_number)"
    if ($Downloaded.ContainsKey($key)) { return $Downloaded[$key] }
    New-Item -ItemType Directory -Force -Path $Temp | Out-Null
    $zip = Join-Path $Temp "$key.zip"
    $folder = Join-Path $Temp $key
    Get-File $Item.Version.download_url $zip
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $folder)
    if (-not (Test-Path -LiteralPath (Join-Path $folder 'manifest.json'))) {
        throw "The download of $name has no manifest.json, so it isn't a Thunderstore mod."
    }
    $Downloaded[$key] = $folder
    return $folder
}

# Puts a package's files where r2modman would: a known folder (plugins, config...) goes to its
# route, loose files go to plugins (.mm.dll to monomod), and other folders are looked inside.
# Settings files that are already in BepInEx\config are kept. $Root is the game folder, or a
# folder to lay the package out in first (Read-Staged).
function Install-ByRules([string]$From, [string]$Name, [string]$Root = $GameDir) {
    foreach ($item in Get-ChildItem -LiteralPath $From -Force) {
        if ($item.PSIsContainer) {
            $key = $item.Name.ToLowerInvariant()
            if ($Routes.Contains($key)) {
                $to = Join-Path $Root $Routes[$key]
                if ($key -ne 'config') { $to = Join-Path $to $Name }
                Copy-Tree $item.FullName $to ($key -eq 'config')
            } else {
                Install-ByRules $item.FullName $Name $Root
            }
        } else {
            $route = $Routes.plugins
            if ($item.Name -like '*.mm.dll') { $route = $Routes.monomod }
            $to = Join-Path $Root (Join-Path $route $Name)
            New-Item -ItemType Directory -Force -Path $to | Out-Null
            Copy-Item -LiteralPath $item.FullName -Destination (Join-Path $to $item.Name) -Force
        }
    }
}

# Deletes a package's folders. Its settings in BepInEx\config stay.
function Remove-Package([string]$Name) {
    foreach ($key in $Routes.Keys) {
        if ($key -eq 'config') { continue }
        $old = Join-Path $GameDir (Join-Path $Routes[$key] $Name)
        if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Recurse -Force }
    }
}

function Install-Package($Item) {
    $name = $Item.Package.full_name

    if ($name -eq $LoaderName) {
        # BepInEx itself: everything inside BepInExPack\ goes in the game folder.
        foreach ($entry in Get-ChildItem -LiteralPath (Join-Path $Item.Unzipped $LoaderRoot) -Force) {
            $to = Join-Path $GameDir $entry.Name
            if ($entry.PSIsContainer) { Copy-Tree $entry.FullName $to }
            else { Copy-Item -LiteralPath $entry.FullName -Destination $to -Force }
        }
        return
    }
    if ($Item.Place) { Install-InPlace $Item; return }

    Remove-Package $name
    Install-ByRules $Item.Unzipped $name
}

# The folders a package ended up in, as text for the screen.
function Get-Places([string]$Name) {
    $places = @()
    foreach ($key in $Routes.Keys) {
        if ($key -eq 'config') { continue }
        $place = Join-Path $Routes[$key] $Name
        if (Test-Path -LiteralPath (Join-Path $GameDir $place)) { $places += $place }
    }
    return ($places -join ', ')
}

# A mod put in by hand (or by a build) under another folder name would now be there twice.
function Show-Copies([string]$Name) {
    $plugins = Join-Path $GameDir $Routes.plugins
    $mine = Join-Path $plugins $Name
    if (-not (Test-Path -LiteralPath $mine)) { return }
    $others = @(Get-ChildItem -LiteralPath $plugins -Recurse -File -Filter '*.dll' |
        Where-Object { -not $_.FullName.StartsWith("$mine\", [StringComparison]::OrdinalIgnoreCase) })
    foreach ($dll in Get-ChildItem -LiteralPath $mine -Recurse -File -Filter '*.dll') {
        foreach ($other in $others) {
            if ($other.Name -ieq $dll.Name) {
                $where = $other.DirectoryName.Substring($GameDir.Length).TrimStart('\')
                Say "    Heads up: $($dll.Name) is also in $where. If that's another copy of this mod, delete one of them." Yellow
            }
        }
    }
}

# ---------- Mods from GitHub ----------

# A GitHub-only mod ($GitHubOnly), shaped like Thunderstore's answer about a package, with the
# release asked for (or the newest) as its latest version. Its zip is downloaded here, since its
# description and the mods it needs are only in the manifest.json inside. Nothing if GitHub has
# no release of it.
function Get-GitHubPackage($Ref) {
    $name = @($GitHubOnly.Keys | Where-Object { $_ -eq "$($Ref.Team)-$($Ref.Name)" })[0]   # spelled our way
    $team, $mod = $name -split '-', 2
    if ($null -eq $script:GitHubReleases) {
        try { $text = Get-Text $Releases }
        catch {
            $problem = $_.Exception
            while ($problem -and -not ($problem -is [Net.WebException])) { $problem = $problem.InnerException }
            if (-not $problem) { $problem = $_.Exception }
            throw "Couldn't reach GitHub ($($problem.Message))"
        }
        $data = ConvertFrom-Json $text
        $script:GitHubReleases = @($data)
    }

    $best = $null
    foreach ($release in $script:GitHubReleases) {
        if ($release.draft -or "$($release.tag_name)" -notmatch "^$([regex]::Escape($GitHubOnly[$name]))-v(\d+\.\d+\.\d+)$") { continue }
        $number = $Matches[1]
        if ($Ref.Version -and $number -ne $Ref.Version) { continue }
        $asset = @($release.assets | Where-Object { $_.name -eq "$name-$number.zip" })[0]
        if (-not $asset) { continue }
        if (-not $best -or [version]$number -gt [version]$best.Number) {
            $best = [pscustomobject]@{ Number = $number; Release = $release; Asset = $asset }
        }
    }
    if (-not $best) {
        if ($Ref.Version) { throw "$($mod -replace '_', ' ') has no version $($Ref.Version) on GitHub." }
        return $null
    }

    $version = [pscustomobject]@{
        version_number = $best.Number
        download_url   = $best.Asset.browser_download_url
        description    = ''
        dependencies   = @()
    }
    $package = [pscustomobject]@{
        full_name          = $name
        name               = $mod
        owner              = $team
        namespace          = $team
        package_url        = $best.Release.html_url
        is_deprecated      = $false
        community_listings = @([pscustomobject]@{ community = $Community })
        latest             = $version
        FromGitHub         = $true
    }
    $folder = Get-Unzipped ([pscustomobject]@{ Package = $package; Version = $version }) $Temp
    $manifest = [IO.File]::ReadAllText((Join-Path $folder 'manifest.json')) | ConvertFrom-Json
    if ("$($manifest.name)" -ne $mod -or "$($manifest.version_number)" -ne $version.version_number) {
        throw "The GitHub download of $($mod -replace '_', ' ') $($version.version_number) holds something else ($($manifest.name) $($manifest.version_number))."
    }
    $version.description = "$($manifest.description)"
    $version.dependencies = @($manifest.dependencies | Where-Object { $_ })
    return $package
}

# ---------- A quick look inside a mod ----------

# BepInEx comes with a reader for .NET code (Mono.Cecil): the game's copy, or the one in the
# BepInEx being installed. It's loaded from memory, so the file isn't held open.
function Get-Cecil($Items) {
    $paths = @(Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
    foreach ($item in $Items) {
        if ($item.Package.full_name -eq $LoaderName -and $item.Unzipped) {
            $paths += Join-Path $item.Unzipped "$LoaderRoot\BepInEx\core\Mono.Cecil.dll"
        }
    }
    foreach ($path in $paths) {
        if (-not (Test-Path -LiteralPath $path)) { continue }
        try { return [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($path)) } catch { }
    }
    return $null
}

# The last word of each type name, for the screen: System.Net.Http.HttpClient -> HttpClient.
function Get-ShortNames($Names) {
    $short = @($Names | ForEach-Object { ($_ -replace '`\d+$', '') -replace '^.*[./]', '' } | Sort-Object -Unique)
    $text = (@($short | Select-Object -First 5) -join ', ')
    if ($short.Count -gt 5) { $text += ', ...' }
    return $text
}

# What one DLL's code refers to. Nothing in the DLL is run: its tables of the outside code
# it uses are read, and the text it carries. Flags are worth asking about, notes are ordinary.
function Get-Look([string]$Path, $Cecil) {
    $flags = New-Object System.Collections.ArrayList
    $notes = New-Object System.Collections.ArrayList
    $bytes = [IO.File]::ReadAllBytes($Path)

    $module = $null
    try {
        $reader = $Cecil.GetType('Mono.Cecil.ModuleDefinition')
        $module = $reader::ReadModule([IO.MemoryStream]::new($bytes))
    } catch {
        [void]$flags.Add("isn't .NET code, so it can't be looked into (code like that can do anything)")
        return [pscustomobject]@{ Flags = $flags; Notes = $notes }
    }

    $types = @{}
    $members = @{}
    $natives = @()
    $names = @()
    $broken = $false
    try {
        foreach ($m in $module.GetMemberReferences()) {
            if (-not $m.DeclaringType) { continue }
            $type = $m.DeclaringType.GetElementType().FullName
            $types[$type] = $true
            $members[('{0}::{1}' -f $type, $m.Name)] = $true
        }
        foreach ($t in $module.GetTypeReferences()) { $types[$t.FullName] = $true }
        $natives = @($module.ModuleReferences | ForEach-Object { $_.Name } | Sort-Object -Unique)
        $names = @($module.Types | ForEach-Object { $_.Name } | Where-Object { $_ -notmatch '^<' })
    } catch {
        $broken = $true
    } finally {
        try { $module.Dispose() } catch { }
    }
    if ($broken) { [void]$flags.Add("its code tables couldn't be read all the way, so this look may miss things") }
    $typeNames = @($types.Keys)
    $memberNames = @($members.Keys)

    # Text in .NET code is UTF-16 and can start at an odd or an even byte, so it's read both ways.
    $text = [Text.Encoding]::Unicode.GetString($bytes)
    if ($bytes.Length -gt 1) { $text += "`n" + [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1) }
    $urls = @([regex]::Matches($text, '(?i)(?:https?|wss?|ftp)://[A-Za-z0-9\-._~:/?#\[\]@!$&''()*+,;=%]{3,200}') |
        ForEach-Object { $_.Value.TrimEnd('.', ',', ')', ';', ':', "'") } |
        Where-Object { $_ -notmatch '(?i)://(www\.)?(w3\.org|schemas\.microsoft\.com|schemas\.xmlsoap\.org|schemas\.openxmlformats\.org)' } |
        Sort-Object -Unique)
    $urlText = ''
    if ($urls.Count -gt 0) {
        $shown = @($urls | Select-Object -First 5 | ForEach-Object { if ($_.Length -gt 90) { $_.Substring(0, 90) + '...' } else { $_ } })
        $urlText = ($shown | ForEach-Object { "`n          $_" }) -join ''
        if ($urls.Count -gt 5) { $urlText += "`n          (and $($urls.Count - 5) more)" }
    }
    # The bytes around a piece of text can read as any letter, so only plain letters count as part of a word.
    $words = @([regex]::Matches($text, '(?i)(?<![A-Za-z0-9_])(?:cmd\.exe|powershell|pwsh|regsvr32|rundll32|schtasks|certutil|mshta|bitsadmin|wscript|cscript)(?![A-Za-z0-9_])|[A-Za-z0-9_\-]+\.(?:bat|ps1|vbs)(?![A-Za-z0-9_])|leveldb|Login Data|api/webhooks') |
        ForEach-Object { $_.Value } | Sort-Object -Unique | Select-Object -First 8)

    # ----- Worth asking about -----

    if (@($memberNames -match '^System\.Diagnostics\.Process::(Start|Kill)$').Count -gt 0 -or $types.ContainsKey('System.Diagnostics.ProcessStartInfo')) {
        [void]$flags.Add('can start or close other programs')
    }
    if ($words.Count -gt 0) { [void]$flags.Add("names programs, scripts or other apps' files: $($words -join ', ')") }

    $net = @($typeNames -match '^(System\.Net\.(?!WebUtility$|Mime\.)|UnityEngine\.Networking\.(UnityWebRequest|DownloadHandler|UploadHandler|CertificateHandler)|UnityEngine\.WWW$|WebSocketSharp\.|NativeWebSocket\.)')
    if ($net.Count -gt 0) { [void]$flags.Add("can use the internet ($(Get-ShortNames $net))$urlText") }

    if ($natives.Count -gt 0) { [void]$flags.Add("calls Windows directly, past the game ($($natives -join ', '))") }

    $loads = @($memberNames -match '^(System\.Reflection\.Assembly::(Load|LoadFrom|LoadFile|UnsafeLoadFrom|LoadWithPartialName)|System\.AppDomain::(Load|ExecuteAssembly|CreateInstance\w*)|System\.Runtime\.InteropServices\.Marshal::GetDelegateForFunctionPointer)$')
    $builds = @($typeNames -match '^(System\.Reflection\.Emit\.(AssemblyBuilder|ModuleBuilder|TypeBuilder|MethodBuilder|DynamicMethod)$|System\.CodeDom\.Compiler\.|Microsoft\.CSharp\.CSharpCodeProvider$)')
    if ($loads.Count + $builds.Count -gt 0) { [void]$flags.Add('can load or make more code while it runs, which this look can''t see') }

    if (@($typeNames -match '^Microsoft\.Win32\.Registry').Count -gt 0) { [void]$flags.Add('can read or change the Windows registry') }

    if (@($memberNames -match '^Steamworks\.SteamUser::(GetAuthSessionTicket|GetAuthTicketForWebApi|RequestEncryptedAppTicket|GetEncryptedAppTicket)$').Count -gt 0) {
        [void]$flags.Add('can ask Steam for a login ticket')
    }

    $odd = @($names | Where-Object { $_ -notmatch '^[\x21-\x7E]+$' })
    if ($odd.Count -ge 5 -and $odd.Count * 5 -ge $names.Count) { [void]$flags.Add('its names are scrambled, as if to hide what it does') }

    # ----- Ordinary, but good to know -----

    $files = @($typeNames -match '^System\.IO\.(File|Directory|FileInfo|DirectoryInfo|FileStream|StreamWriter|StreamReader)$')
    if ($files.Count -gt 0) {
        $line = 'reads and writes files'
        if (@($memberNames -match '^System\.IO\.(File|Directory|FileInfo|DirectoryInfo)::Delete$').Count -gt 0) { $line += ', and can delete them' }
        [void]$notes.Add($line)
    }
    if ($net.Count -eq 0 -and $urls.Count -gt 0) { [void]$notes.Add("mentions web addresses:$urlText") }
    if ($members.ContainsKey('UnityEngine.Application::OpenURL')) { [void]$notes.Add('can open web links in your browser') }
    if (@($memberNames -match '^UnityEngine\.GUIUtility::(get|set)_systemCopyBuffer$').Count -gt 0) { [void]$notes.Add('reads or sets the clipboard') }
    if (@($memberNames -match '^System\.Environment::get_(UserName|MachineName|UserDomainName)$').Count -gt 0) { [void]$notes.Add('reads your Windows user name or PC name') }

    return [pscustomobject]@{ Flags = $flags; Notes = $notes }
}

# Prints the look at one downloaded package. True if something in it is worth asking about.
function Show-Look($Item, $Cecil) {
    $flagged = $false
    Say ('  {0} {1}' -f (Show-Name $Item.Package), $Item.Version.version_number)

    $programs = @('.exe', '.bat', '.cmd', '.ps1', '.vbs', '.msi', '.scr', '.com', '.lnk', '.jar', '.sh')
    foreach ($file in Get-ChildItem -LiteralPath $Item.Unzipped -Recurse -File | Where-Object { $programs -contains $_.Extension.ToLowerInvariant() }) {
        Say "    ! comes with a program or script: $($file.Name)" Yellow
        $flagged = $true
    }

    $dlls = @(Get-ChildItem -LiteralPath $Item.Unzipped -Recurse -File -Filter '*.dll')
    if ($dlls.Count -eq 0) { Say '    no code in it (no DLL files)' }
    foreach ($dll in $dlls) {
        if (-not $Cecil) {
            Say "    ! $($dll.Name): couldn't be looked into (BepInEx's code reader, Mono.Cecil, wasn't found)" Yellow
            $flagged = $true
            continue
        }
        $look = Get-Look $dll.FullName $Cecil
        if ($look.Flags.Count -eq 0 -and $look.Notes.Count -eq 0) {
            Say "    $($dll.Name): nothing that stands out"
            continue
        }
        Say "    $($dll.Name)"
        foreach ($line in $look.Flags) { Say "      ! $line" Yellow; $flagged = $true }
        foreach ($line in $look.Notes) { Say "      - $line" }
    }
    return $flagged
}

# ---------- Mods put in the game another way (-UpdateAll) ----------

# The BepInEx plugins in a DLL: id, name and version, from its [BepInPlugin] lines. Nothing in
# it is run. A DLL that isn't a plugin (a library a mod brings along) has none.
function Get-PluginInfo([string]$Path, $Cecil) {
    $found = @()
    $module = $null
    try {
        $reader = $Cecil.GetType('Mono.Cecil.ModuleDefinition')
        $module = $reader::ReadModule([IO.MemoryStream]::new([IO.File]::ReadAllBytes($Path)))
        foreach ($type in $module.Types) {
            foreach ($attribute in $type.CustomAttributes) {
                if ($attribute.AttributeType.FullName -ne 'BepInEx.BepInPlugin' -or $attribute.ConstructorArguments.Count -lt 3) { continue }
                $found += [pscustomobject]@{
                    Guid    = [string]$attribute.ConstructorArguments[0].Value
                    Name    = [string]$attribute.ConstructorArguments[1].Value
                    Version = [string]$attribute.ConstructorArguments[2].Value
                }
            }
        }
    } catch {
    } finally {
        if ($module) { try { $module.Dispose() } catch { } }
    }
    return ,$found
}

# The DLL under a folder that holds the plugin with this id, or nothing.
function Find-PluginDll([string]$Folder, [string]$Guid, $Cecil) {
    if (-not (Test-Path -LiteralPath $Folder)) { return $null }
    foreach ($dll in Get-ChildItem -LiteralPath $Folder -Recurse -File | Where-Object { $_.Extension -ieq '.dll' }) {
        foreach ($plugin in (Get-PluginInfo $dll.FullName $Cecil)) {
            if ($plugin.Guid -eq $Guid) { return $dll }
        }
    }
    return $null
}

# A name as Thunderstore might spell it: Bubble_Shell, BubbleShell and "Bubble Shell" are one.
function Get-Key([string]$Text) { return ("$Text".ToLowerInvariant() -replace '[^a-z0-9]', '') }

# Finds each plugin in the plugins folder that isn't in a Thunderstore mod's folder (-Update's)
# among On-Together's packages: by its name, its DLL's or its folders', and where more than one
# package has that name, by the plugin id inside each package's DLL. Fills $InPlace.
function Find-HandPut($Installed) {
    $plugins = Join-Path $GameDir $Routes.plugins
    if (-not (Test-Path -LiteralPath $plugins)) { return }
    $theirs = @($Installed | ForEach-Object { (Join-Path $plugins $_.FullName) + '\' })
    $dlls = @(Get-ChildItem -LiteralPath $plugins -Recurse -File | Where-Object {
        $path = $_.FullName
        $_.Extension -ieq '.dll' -and @($theirs | Where-Object { $path.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }).Count -eq 0
    })
    if ($dlls.Count -eq 0) { return }

    $cecil = Get-Cecil @()
    if (-not $cecil) {
        Say 'The mods put in by hand stay as they are: BepInEx''s code reader (Mono.Cecil) wasn''t found, so they can''t be told apart.' Yellow
        return
    }

    Say 'Finding the mods put in by hand on Thunderstore...'
    $byKey = @{}
    foreach ($package in @(Get-Json "https://thunderstore.io/c/$Community/api/v1/package/")) {
        if (-not $package) { continue }
        $key = Get-Key $package.name
        if (-not $byKey.ContainsKey($key)) { $byKey[$key] = @() }
        $byKey[$key] += $package
    }
    foreach ($name in $GitHubOnly.Keys) {   # ours from GitHub (unzipped from a release, say) are updated from there
        $team, $mod = $name -split '-', 2
        $key = Get-Key $mod
        if (-not $byKey.ContainsKey($key)) { $byKey[$key] = @() }
        if (@($byKey[$key] | Where-Object { $_.full_name -eq $name }).Count -eq 0) {
            $byKey[$key] += [pscustomobject]@{ full_name = $name; name = $mod; owner = $team }
        }
    }

    $missing = @()
    foreach ($dll in $dlls) {
        $relative = $dll.DirectoryName.Substring($plugins.Length).Trim('\')
        $top = $relative.Split('\')[0]
        foreach ($plugin in (Get-PluginInfo $dll.FullName $cecil)) {
            $label = $plugin.Name
            if (-not $label) { $label = $dll.BaseName }

            $keys = @((Get-Key $plugin.Name), (Get-Key $dll.BaseName))
            if ($relative) { $keys += (Get-Key (Split-Path $relative -Leaf)), (Get-Key $top) }
            $candidates = @($keys | Where-Object { $_ -and $byKey.ContainsKey($_) } | Sort-Object -Unique | ForEach-Object { $byKey[$_] })

            $match = $null
            if ($candidates.Count -eq 1) { $match = $candidates[0] }
            elseif ($candidates.Count -gt 1) {
                # More than one mod by that name (Focus Anywhere): the one holding this plugin.
                foreach ($candidate in $candidates) {
                    $package = Get-Json "$Api/$($candidate.owner)/$($candidate.name)/"
                    if (-not $package) { continue }
                    $unzipped = Get-Unzipped ([pscustomobject]@{ Package = $package; Version = $package.latest }) $Temp
                    if (Find-PluginDll $unzipped $plugin.Guid $cecil) { $match = $candidate; break }
                }
            }
            if (-not $match) { $missing += $label; continue }

            $key = $match.full_name.ToLowerInvariant()
            $where = $dll.DirectoryName.Substring($GameDir.Length).TrimStart('\')
            $other = @($Installed | Where-Object { $_.FullName -eq $match.full_name })
            if ($other.Count -gt 0) {
                Say "  Heads up: $label is in the game twice, in $where and in $(Join-Path $Routes.plugins $other[0].FullName). Delete one of them." Yellow
                continue
            }
            if ($InPlace.ContainsKey($key)) {
                # Another plugin of the same mod, or the same mod in a second folder.
                if ($InPlace[$key].Top -ne $top) {
                    Say "  Heads up: $label is in the game twice, in $($InPlace[$key].Where) and in $where. Only the first is updated; delete one of them." Yellow
                }
                continue
            }
            $InPlace[$key] = [pscustomobject]@{
                FullName = $match.full_name
                Folder   = $dll.DirectoryName       # where the new files go
                Where    = $where                   # the same, for the screen
                Top      = $top                     # its folder in plugins ('' = loose in plugins)
                Dll      = $dll.FullName
                Guid     = $plugin.Guid
                Version  = $plugin.Version
                From     = ''                       # set by Read-Staged
                NewDll   = ''
                Config   = ''
            }
        }
    }
    if ($missing.Count -gt 0) {
        Say "  Not on Thunderstore, so they stay as they are: $(($missing | Sort-Object -Unique) -join ', ')"
    }
}

# Lays a package out the usual way in a folder of its own, and finds the folder in it that holds
# the plugin put in by hand: that folder's files are what goes where the old DLL is. Gives the
# reason when the package can't be put in that way.
function Read-Staged($Item, $Cecil) {
    $place = $Item.Place
    $name = $Item.Package.full_name
    $stage = Join-Path $Temp "$name-laid-out"
    Install-ByRules $Item.Unzipped $name $stage
    foreach ($key in 'core', 'patchers', 'monomod') {
        if (Test-Path -LiteralPath (Join-Path $stage $Routes[$key])) {
            return "$(Show-Name $Item.Package) brings files for $($Routes[$key]) too, so it isn't updated in $($place.Where). Install it with: Add-Mod $name"
        }
    }
    $dll = Find-PluginDll (Join-Path $stage (Join-Path $Routes.plugins $name)) $place.Guid $Cecil
    if (-not $dll) {
        return "$($place.Where) holds a different mod from Thunderstore's $name (its plugin $($place.Guid) isn't in that one), so it stays as it is."
    }
    $place.From = $dll.DirectoryName
    $place.NewDll = $dll.Name
    $place.Config = Join-Path $stage $Routes.config
    return $null
}

# Puts a package laid out by Read-Staged where the mod put in by hand is: the files beside its
# plugin DLL go beside the old one (Thunderstore's own manifest, icon, readme and changelog stay
# out), and settings files go in BepInEx\config unless they're there already. An old DLL by
# another name is deleted, so the mod doesn't load twice, and so is old debug info the new
# version doesn't come with. Other files in the folder are kept.
function Install-InPlace($Item) {
    $place = $Item.Place
    $theirs = 'manifest.json', 'icon.png', 'README.md', 'CHANGELOG.md'
    foreach ($entry in Get-ChildItem -LiteralPath $place.From -Force) {
        $target = Join-Path $place.Folder $entry.Name
        if ($entry.PSIsContainer) { Copy-Tree $entry.FullName $target }
        elseif ($theirs -notcontains $entry.Name) { Copy-Item -LiteralPath $entry.FullName -Destination $target -Force }
    }
    $old = Split-Path $place.Dll -Leaf
    if ($old -ne $place.NewDll -and (Test-Path -LiteralPath $place.Dll)) { Remove-Item -LiteralPath $place.Dll -Force }
    $base = [IO.Path]::GetFileNameWithoutExtension($old)
    foreach ($debug in "$base.pdb", "$base.dll.mdb", "$base.mdb") {
        $path = Join-Path $place.Folder $debug
        if ((Test-Path -LiteralPath $path) -and -not (Test-Path -LiteralPath (Join-Path $place.From $debug))) {
            Remove-Item -LiteralPath $path -Force
        }
    }
    if (Test-Path -LiteralPath $place.Config) { Copy-Tree $place.Config (Join-Path $GameDir $Routes.config) $true }
}

# ---------- -List ----------

function Show-List {
    if (Test-Installed $LoaderName) {
        $version = (Get-Item -LiteralPath (Join-Path $GameDir $LoaderFile)).VersionInfo.FileVersion
        Say "BepInEx $version"
    } else {
        Say 'BepInEx isn''t installed yet (installing a mod puts it in).'
    }

    $installed = Get-InstalledMods
    Say ''
    if ($installed.Count -eq 0) { Say 'No mods from Thunderstore.' }
    else {
        $source = 'Thunderstore'
        if (@($installed | Where-Object { $GitHubOnly.Contains($_.FullName) }).Count -gt 0) { $source = 'Thunderstore and GitHub' }
        Say "From $source ($($installed.Count)):"
        foreach ($mod in $installed) {
            $from = ''
            if ($GitHubOnly.Contains($mod.FullName)) { $from = ', from GitHub' }
            Say ('  {0} {1}  ({2}{3})' -f ($mod.Name -replace '_', ' '), $mod.Version, $mod.FullName, $from)
        }
    }

    $plugins = Join-Path $GameDir $Routes.plugins
    if (Test-Path -LiteralPath $plugins) {
        $mine = @($installed | ForEach-Object { $_.FullName })
        $others = @(Get-ChildItem -LiteralPath $plugins | Where-Object {
            ($_.PSIsContainer -and $mine -notcontains $_.Name) -or (-not $_.PSIsContainer -and $_.Extension -ieq '.dll')
        } | Sort-Object Name | ForEach-Object { $_.Name })
        if ($others.Count -gt 0) {
            Say ''
            Say "Put there another way, by hand or by a build ($($others.Count)). Only -UpdateAll touches these (it updates them where they are):"
            Say "  $($others -join ', ')"
        }
    }
}

# ---------- -Remove ----------

function Remove-Mods([string[]]$Wanted) {
    if ($Wanted.Count -eq 0) { throw 'Say which mod to remove, like: Add-Mod -Remove Awe-Dawn    (Add-Mod -List shows them)' }
    $installed = Get-InstalledMods
    $targets = @()
    foreach ($text in $Wanted) {
        $word = $text.Trim().Trim('"', "'")
        # Team-Mod, a link, or just the mod's name if only one mod in the game has it.
        $hits = @($installed | Where-Object { $_.FullName -eq $word -or $_.Name -eq $word })
        if ($hits.Count -eq 0) {
            $ref = $null
            try { $ref = Read-ModRef $word } catch { }
            if ($ref) { $hits = @($installed | Where-Object { $_.FullName -eq "$($ref.Team)-$($ref.Name)" }) }
            if ($ref -and "$($ref.Team)-$($ref.Name)" -eq $LoaderName) {
                throw 'This script doesn''t remove BepInEx itself. To do that, delete the BepInEx folder, winhttp.dll and doorstop_config.ini from the game folder.'
            }
        }
        if ($hits.Count -gt 1) {
            throw "More than one mod in the game is called $word ($(@($hits | ForEach-Object { $_.FullName }) -join ', ')). Use its Team-Mod name."
        }
        if ($hits.Count -eq 0) {
            if ($word -notmatch '[/\\:]' -and (Test-Path -LiteralPath (Join-Path $GameDir (Join-Path $Routes.plugins $word)))) {
                throw "$word didn't come from Thunderstore, so this script leaves it alone. To remove it, delete $(Join-Path $Routes.plugins $word) yourself."
            }
            throw "$word isn't one of the Thunderstore mods in the game. See them with: Add-Mod -List"
        }
        $hit = $hits[0]
        if (@($targets | Where-Object { $_.FullName -eq $hit.FullName }).Count -eq 0) { $targets += $hit }
    }

    # A mod that another mod needs.
    $going = @($targets | ForEach-Object { $_.FullName })
    foreach ($target in $targets) {
        $needers = @()
        foreach ($mod in $installed) {
            if ($going -contains $mod.FullName) { continue }
            foreach ($dependency in $mod.Dependencies) {
                $ref = $null
                try { $ref = Read-ModRef $dependency } catch { }
                if ($ref -and "$($ref.Team)-$($ref.Name)" -eq $target.FullName) { $needers += $mod.FullName }
            }
        }
        if ($needers.Count -gt 0) {
            if (-not $Force) { throw "$($target.FullName) is needed by $($needers -join ', '). Remove those as well, or add -Force." }
            Say ''
            Say "  $($needers -join ', ') will stop working without $($target.FullName)." Yellow
        }
    }

    if (Test-GameRunning) { throw 'Close On-Together first: a mod the game has loaded can''t be removed while it runs. Then run this again.' }

    Say ''
    foreach ($target in $targets) {
        Remove-Package $target.FullName
        Say ('  {0} {1}  removed' -f ($target.Name -replace '_', ' '), $target.Version) Green
    }
    Say ''
    Say 'Done. Settings these mods saved in BepInEx\config are kept.' Green
}

# ---------- Installing and updating ----------

# $FromGame: the mods named are the ones in the game already (-Update).
function Install-Mods([string[]]$Wanted, [bool]$FromGame) {

    # ----- What to install: the mods asked for, then what they need -----

    $known = @{}    # Team-Mod in small letters -> its item
    $asked = New-Object System.Collections.ArrayList
    foreach ($text in $Wanted) {
        $ref = Read-ModRef $text
        $github = $GitHubOnly.Contains("$($ref.Team)-$($ref.Name)")
        $where = 'Thunderstore'
        if ($github) {
            $where = 'GitHub'
            try { $package = Get-GitHubPackage $ref }
            catch {
                if (-not $FromGame) { throw }
                Say "  $($_.Exception.Message), so $($ref.Team)-$($ref.Name) stays as it is." Yellow
                continue
            }
        }
        else { $package = Get-Json "$Api/$($ref.Team)/$($ref.Name)/" }
        if (-not $package) {
            if (-not $FromGame -and $github) { throw "GitHub has no download of $($ref.Name -replace '_', ' ') yet." }
            if (-not $FromGame) { throw "$where has no mod called $($ref.Name) by $($ref.Team)." }
            Say "  $($ref.Team)-$($ref.Name) isn't on $where (any more), so it stays as it is." Yellow
            continue
        }
        $key = $package.full_name.ToLowerInvariant()
        if ($known.ContainsKey($key)) { continue }

        $communities = @($package.community_listings | ForEach-Object { $_.community })
        if ($communities -notcontains $Community -and -not $Force -and -not $FromGame) {
            throw "$($package.full_name) isn't an On-Together mod on Thunderstore (it's listed for: $($communities -join ', ')). Add -Force to install it anyway."
        }

        $version = $package.latest
        if ($ref.Version -and -not $github) {   # Get-GitHubPackage picked the version already
            $version = Get-Json "$Api/$($package.namespace)/$($package.name)/$($ref.Version)/"
            if (-not $version) { throw "$(Show-Name $package) has no version $($ref.Version) on Thunderstore." }
        }
        $item = [pscustomobject]@{ Package = $package; Version = $version; Asked = $true; Needs = ''; Unzipped = ''; Had = $null; Skip = $false; Dropped = $false; Place = $InPlace[$key] }
        $known[$key] = $item
        [void]$asked.Add($item)
    }

    # Each package after the packages it needs, so BepInEx comes first.
    $plan = New-Object System.Collections.ArrayList
    $visited = @{}
    function Add-ToPlan($Item) {
        $key = $Item.Package.full_name.ToLowerInvariant()
        if ($visited.ContainsKey($key)) { return }
        $visited[$key] = $true
        foreach ($dependency in @($Item.Version.dependencies)) {
            $ref = Read-ModRef $dependency
            $needed = "$($ref.Team)-$($ref.Name)".ToLowerInvariant()
            if (-not $known.ContainsKey($needed)) {
                $package = Get-Json "$Api/$($ref.Team)/$($ref.Name)/"
                if (-not $package) {
                    Say "  $(Show-Name $Item.Package) needs $($ref.Team)-$($ref.Name), which isn't on Thunderstore." Yellow
                    continue
                }
                $known[$needed] = [pscustomobject]@{ Package = $package; Version = $package.latest; Asked = $false; Needs = ''; Unzipped = ''; Had = $null; Skip = $false; Dropped = $false; Place = $InPlace[$needed] }
            }
            $other = $known[$needed]
            if ($ref.Version -and (-not $other.Needs -or (Test-Older $other.Needs $ref.Version))) { $other.Needs = $ref.Version }
            Add-ToPlan $other
        }
        [void]$plan.Add($Item)
    }
    foreach ($item in $asked) { Add-ToPlan $item }

    # ----- What's already there -----

    $todo = New-Object System.Collections.ArrayList
    $replaced = @()
    foreach ($item in $plan) {
        $name = $item.Package.full_name
        $there = Test-Installed $name
        $have = Get-InstalledVersion $name
        $want = $item.Version.version_number
        $skip = $false
        if ($name -eq $LoaderName) { $skip = $there -and -not ($item.Asked -and $Force -and -not $LookOnly) }
        elseif ($item.Asked -and $LookOnly -and -not $FromGame) { $skip = $false }         # asked to look: look, whatever is there
        elseif ($item.Asked -and $item.Place) { $skip = -not $Force -and -not (Test-Older $have $want) }   # put in by hand: a newer build stays too
        elseif ($item.Asked) { $skip = $there -and $have -eq $want -and -not $Force }
        else { $skip = $there -and (-not $have -or -not (Test-Older $have $item.Needs)) }   # a needed mod: any new enough version will do

        $item.Had = $have
        $item.Skip = $skip
        if (-not $skip) {
            [void]$todo.Add($item)
            if ($there) { $replaced += (Show-Name $item.Package) }
        }
    }

    if (-not $LookOnly -and $replaced.Count -gt 0 -and (Test-GameRunning)) {
        throw "Close On-Together first: mods the game has loaded can't be replaced while it runs ($($replaced -join ', ')). Then run this again."
    }
    $running = Test-GameRunning

    if ($todo.Count -gt 0) {
        New-Item -ItemType Directory -Force -Path $Temp | Out-Null
        $sources = @($todo | ForEach-Object { if ($_.Package.FromGitHub) { 'GitHub' } else { 'Thunderstore' } } | Sort-Object -Unique -Descending)
        Say "Downloading $($todo.Count) from $($sources -join ' and ')..."
        foreach ($item in $todo) { $item.Unzipped = Get-Unzipped $item $Temp }
    }

    # ----- A mod put in by hand is only replaced by a package that has the same plugin -----

    $cecil = $null
    if ($todo.Count -gt 0) { $cecil = Get-Cecil $todo }
    foreach ($item in @($todo)) {
        if (-not $item.Place) { continue }
        $problem = Read-Staged $item $cecil
        if (-not $problem) { continue }
        Say "  $problem" Yellow
        $item.Dropped = $true
        [void]$todo.Remove($item)
    }

    # ----- A look inside before anything goes in the game -----

    $toLook = @($todo | Where-Object { $_.Package.full_name -ne $LoaderName })
    if ($toLook.Count -gt 0) {
        Say ''
        Say 'A quick look inside (what the code can reach; it can''t promise a mod is safe):'
        $flagged = $false
        foreach ($item in $toLook) { if (Show-Look $item $cecil) { $flagged = $true } }

        if ($flagged -and -not $LookOnly) {
            Say ''
            if ($Yes) { Say 'The lines marked ! are worth knowing about. Installing anyway (-Yes).' Yellow }
            else {
                Say 'The lines marked ! are worth knowing about before you install.' Yellow
                $answer = ''
                try { $answer = Read-Host 'Install anyway? (y/n)' } catch { }
                if ("$answer".Trim() -notmatch '^(y|yes)$') {
                    Say ''
                    Say 'Nothing was installed. (Add -Yes to install without being asked.)' Yellow
                    $script:Code = 1
                    return
                }
            }
        }
    }
    if ($LookOnly) {
        Say ''
        Say 'Only looked: nothing was installed.' Green
        return
    }

    # ----- Install -----

    Say ''
    $current = 'already there'
    if ($FromGame) { $current = 'up to date' }
    foreach ($item in $plan) {
        $name = $item.Package.full_name
        $label = '  {0} {1}' -f (Show-Name $item.Package), $item.Version.version_number
        if ($item.Dropped) { continue }
        if ($item.Skip) {
            if ($name -eq $LoaderName) { Say '  BepInEx  (already in the game)' }
            elseif ($item.Place -and (Test-Older $item.Version.version_number $item.Had)) {
                Say ('  {0} {1}  (newer than Thunderstore''s {2}, in {3})' -f (Show-Name $item.Package), $item.Had, $item.Version.version_number, $item.Place.Where)
            }
            elseif ($item.Had -and $item.Had -ne $item.Version.version_number) { Say ('  {0} {1}  ({2})' -f (Show-Name $item.Package), $item.Had, $current) }
            else { Say "$label  ($current)" }
            continue
        }

        Install-Package $item
        if ($name -eq $LoaderName) {
            Say "$label  installed" Green
            continue
        }
        $what = 'installed'
        if ($item.Had -and $item.Had -ne $item.Version.version_number) { $what = "installed (was $($item.Had))" }
        elseif ($item.Had) { $what = 'installed again' }
        $from = ''
        if ($item.Package.FromGitHub) { $from = ' from GitHub' }
        Say "$label by $($item.Package.owner)$from  $what" Green
        Say "    $($item.Version.description)"
        if ($item.Place) { Say "    in $($item.Place.Where), where it was" }
        else { Say "    in $(Get-Places $name)" }
        if ($item.Package.is_deprecated) { Say '    Thunderstore marks this mod as deprecated (no longer kept up).' Yellow }
        if (-not $item.Place) { Show-Copies $name }
    }

    Say ''
    if ($todo.Count -eq 0 -and $FromGame) { Say 'Nothing to do: every mod is at its newest version.' Green }
    elseif ($todo.Count -eq 0) { Say 'Nothing to do: everything is already there.' Green }
    elseif ($running) { Say 'Done. On-Together is running: restart it to load the new mods.' Green }
    else { Say 'Done. Start the game from Steam as usual.' Green }
}

# ---------- Main ----------

$Temp = Join-Path ([IO.Path]::GetTempPath()) ('OnTogether-add-mod-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))

try {
    if ($env:OS -ne 'Windows_NT') { throw 'This script is for Windows.' }
    if (@($List, $Update, $UpdateAll, $Remove | Where-Object { $_ }).Count -gt 1) { throw 'Use one of -List, -Update, -UpdateAll and -Remove at a time.' }

    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    Say ''
    Say 'Mods for On-Together, straight from Thunderstore' Cyan
    Say ''

    $Mods = @($Mods | ForEach-Object { $_ -split '[\s,]+' } | Where-Object { $_ })
    if ($UpdateAll -and $Mods.Count -gt 0) { throw "-UpdateAll updates every mod in the game, so it takes no mod names (got: $($Mods -join ' '))." }
    if ($Mods.Count -eq 0 -and -not ($List -or $Update -or $UpdateAll -or $Remove)) {
        Say 'Paste a Thunderstore link (for several, put spaces between them), then press Enter:'
        $typed = ''
        try { $typed = Read-Host } catch { }
        $Mods = @("$typed" -split '[\s,]+' | Where-Object { $_ })
        Say ''
        if ($Mods.Count -eq 0) { throw 'No link given. Example: Add-Mod https://thunderstore.io/c/on-together/p/Awe/Dawn/' }
    }

    if ($GameDir) {
        if (-not (Test-Path -LiteralPath $GameDir -PathType Container)) { throw "There's no folder $GameDir" }
        $GameDir = (Resolve-Path -LiteralPath $GameDir).ProviderPath.TrimEnd('\')
    } else {
        $GameDir = Find-GameDir
        if (-not $GameDir) { throw "Couldn't find On-Together in Steam. Say where it is: Add-Mod <link> -GameDir `"<the folder with OnTogether.exe>`"" }
    }
    if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'UnityPlayer.dll'))) {
        throw "$GameDir doesn't look like the game's folder (no UnityPlayer.dll in it). Use the folder with OnTogether.exe."
    }
    Say "Game folder: $GameDir"

    if ($List) { Show-List }
    elseif ($Remove) { Remove-Mods $Mods }
    elseif ($UpdateAll -or ($Update -and $Mods.Count -eq 0)) {
        $installed = Get-InstalledMods
        $inGame = @($installed | ForEach-Object { $_.FullName })
        if ($UpdateAll) {
            Find-HandPut $installed
            $inGame += @($InPlace.Values | ForEach-Object { $_.FullName } | Sort-Object)
        }
        if ($inGame.Count -eq 0) { Say ''; Say 'There are no mods in the game that Thunderstore has, so nothing to update.' }
        else { Install-Mods $inGame $true }
    }
    else { Install-Mods $Mods $false }
}
catch {
    Say ''
    Say $_.Exception.Message Red
    $Code = 1
}
finally {
    if (Test-Path -LiteralPath $Temp) { Remove-Item -LiteralPath $Temp -Recurse -Force -ErrorAction SilentlyContinue }
}
exit $Code
