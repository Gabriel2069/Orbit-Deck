#!/usr/bin/env bash
# One-time provisioning for the Orbit Desk signing channel. Run on your Mac,
# never in Actions. No secrets are printed or committed.
set -euo pipefail
umask 077
repo=Gabriel2069/phonebox
root="$HOME/.orbit-desk-signing"
mode="${1:-}"
case "$mode" in
  --new-key|--existing-key) ;;
  *) echo "Usage: bash provision-orbit-signing.sh --new-key | --existing-key"; exit 2 ;;
esac
command -v gh >/dev/null || { echo "Install GitHub CLI (gh) and sign in first."; exit 1; }
gh auth status >/dev/null 2>&1 || { echo "Run gh auth login first."; exit 1; }
[ "$(gh api user --jq .login)" = "Gabriel2069" ] || { echo "Sign in as Gabriel2069."; exit 1; }
existing="$(gh secret list --repo "$repo" --json name --jq '.[].name')"
if printf '%s\n' "$existing" | grep -q '^PHONEBOX_'; then
  echo "Signing secrets already exist. Refusing to overwrite. Recover the original key instead."
  exit 1
fi
mkdir -p "$root"
chmod 700 "$root"
if [ "$mode" = "--new-key" ]; then
  command -v keytool >/dev/null || { echo "JDK 17 with keytool is required."; exit 1; }
  command -v openssl >/dev/null || exit 1
  key="$root/orbit.p12"
  passfile="$root/store-password"
  if [ ! -f "$key" ] && [ ! -f "$passfile" ]; then
    openssl rand -hex 32 > "$passfile"
    export ORBIT_PASSWORD="$(cat "$passfile")"
    keytool -genkeypair -storetype PKCS12 -keystore "$key" \
      -storepass:env ORBIT_PASSWORD -keypass:env ORBIT_PASSWORD \
      -alias orbit -keyalg RSA -keysize 3072 -validity 10000 \
      -dname 'CN=Orbit Desk, O=Personal Android Distribution'
  elif [ ! -f "$key" ] || [ ! -f "$passfile" ]; then
    echo "Incomplete local key state. Restore the backup rather than creating a replacement."; exit 1
  fi
  export ORBIT_PASSWORD="$(cat "$passfile")"
  store_password="$ORBIT_PASSWORD"
  key_password="$ORBIT_PASSWORD"
  alias=orbit
else
  read -r -p 'Path to the original signing keystore: ' key
  [ -f "$key" ] || { echo "Key not found."; exit 1; }
  read -r -p 'Key alias: ' alias
  read -r -s -p 'Store password: ' store_password; echo
  read -r -s -p 'Key password: ' key_password; echo
  export ORBIT_PASSWORD="$store_password"
fi
command -v keytool >/dev/null || { echo "JDK with keytool is required."; exit 1; }
keytool -list -keystore "$key" -storepass:env ORBIT_PASSWORD -alias "$alias" >/dev/null
echo "This sends the signing key only to encrypted GitHub repository secrets for $repo."
read -r -p 'Type ORBIT to continue: ' confirm
[ "$confirm" = ORBIT ] || exit 1
# The base64 string is passed over stdin; passwords are never CLI arguments.
base64 < "$key" | tr -d '\n' | gh secret set PHONEBOX_KEYSTORE_BASE64 --repo "$repo"
printf '%s' "$store_password" | gh secret set PHONEBOX_STORE_PASSWORD --repo "$repo"
printf '%s' "$alias" | gh secret set PHONEBOX_KEY_ALIAS --repo "$repo"
printf '%s' "$key_password" | gh secret set PHONEBOX_KEY_PASSWORD --repo "$repo"
unset ORBIT_PASSWORD store_password key_password
echo "Signing secrets configured. Keep the original keystore and password backed up privately."
echo "Do not upload the keystore or password files to GitHub, Drive or chat."
