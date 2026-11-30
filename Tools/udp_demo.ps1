<#
 UDP demo sender for the AMI Shooting Simulation.
 Run from the project root:
   powershell -ExecutionPolicy Bypass -File .\Tools\udp_demo.ps1 -Mode basic
   powershell -ExecutionPolicy Bypass -File .\Tools\udp_demo.ps1 -Mode malformed
   powershell -ExecutionPolicy Bypass -File .\Tools\udp_demo.ps1 -Mode flood -Count 6000
 Message format: COMMAND|payload   (UTF-8 text, one message per datagram, max 1024 bytes)
 Different ports/target:  -Ports 6001,6002  -Target 192.168.1.20
#>
param(
    [string]$Target = "127.0.0.1",
    [int[]]$Ports = @(5001, 5002, 5003),
    [ValidateSet("basic", "malformed", "flood")]
    [string]$Mode = "basic",
    [int]$Count = 3000
)

$client = New-Object System.Net.Sockets.UdpClient

function Send-Bytes([byte[]]$bytes, [int]$port) {
    [void]$client.Send($bytes, $bytes.Length, $Target, $port)
}

function Send-Text([string]$text, [int]$port) {
    Send-Bytes ([System.Text.Encoding]::UTF8.GetBytes($text)) $port
}

try {
    switch ($Mode) {
        "basic" {
            foreach ($port in $Ports) {
                Send-Text "PING|hello from the demo script (port $port)" $port
                Send-Text "MSG|second message on port $port" $port
            }
            Write-Host "Sent 2 valid messages to each port: $($Ports -join ', ')"
        }
        "malformed" {
            foreach ($port in $Ports) {
                Send-Text "42BAD|command starts with a digit" $port
                Send-Text "|no command name" $port
                Send-Bytes ([byte[]](0xC3, 0x28)) $port
                Send-Text ("MSG|control character " + [char]7) $port
                Send-Text ("MSG|" + ("A" * 1500)) $port
                Send-Text "PING|still alive after bad input (port $port)" $port
            }
            Write-Host "Sent 5 malformed + 1 valid message to each port: $($Ports -join ', ')"
        }
        "flood" {
            for ($i = 0; $i -lt $Count; $i++) {
                $port = $Ports[$i % $Ports.Count]
                Send-Text "FLOOD|$i" $port
            }
            Write-Host "Sent $Count messages, round-robin over: $($Ports -join ', ')"
        }
    }
}
finally {
    $client.Close()
}