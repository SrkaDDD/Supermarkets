#!/bin/bash
mkdir -p ~/.ssh
cat > /tmp/newkey.txt << 'ENDOFKEY'
ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIGi+wehVd4NJmg8mCdomSW8GHXrrl9cdF1Ydczovp0S7 Administrator@WIN-1DPTKFFOV9J
ENDOFKEY
cat /tmp/newkey.txt >> ~/.ssh/authorized_keys
chmod 600 ~/.ssh/authorized_keys
chmod 700 ~/.ssh
echo "Gotovo. Kljuc:"
cat ~/.ssh/authorized_keys
