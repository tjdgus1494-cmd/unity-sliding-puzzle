# Oracle Cloud deployment status

Updated: 2026-07-31

This file records infrastructure progress without production credentials,
access tokens, SSH keys, or public IP addresses.

## Completed

- Created a dedicated `tile-puzzle` compartment.
- Created `tile-puzzle-vcn` with separate public and private subnets.
- Created an Always Free Oracle Linux API VM in the public subnet.
- Added swap and installed Node.js 24 LTS from the official verified archive.
- Uploaded and extracted the production server bundle.
- Installed production dependencies with `npm ci --omit=dev`.
- Created the `tilepuzzle` service account and `/opt/tile-puzzle/server`.
- Created an Always Free MySQL DB system in the private subnet.
- Enabled DB deletion protection.
- Restricted MySQL port 3306 ingress to the API VM private address.
- Confirmed TCP connectivity from the API VM to the private MySQL endpoint.
- Opened public HTTP/HTTPS ports for the future Caddy entry point.
- Created the `tile_puzzle` database and least-privilege runtime account.
- Applied SQL migrations to the production database.
- Configured the service-defined MySQL CA chain and verified TLS connectivity.
- Created `/etc/tile-puzzle-api.env` directly on the VM with restricted
  permissions.
- Installed and enabled the `tile-puzzle-api` systemd service.
- Installed and enabled Caddy as the public HTTPS reverse proxy.
- Verified the public health endpoint through HTTPS.
- Updated the Unity production API URL.
- Built and installed the Android APK on a physical device.
- Verified cloud login, record submission, and online leaderboard retrieval
  from the device.

## Pending

- Replace the Android debug signing certificate with a protected release
  keystore before store distribution.
- Complete final release regression testing and store-specific packaging.
- Continue operational monitoring, backups, and credential rotation.

## Security notes

- Port 8080 must remain bound to loopback and must not be exposed publicly.
- Port 3306 must remain private.
- Actual `.env` files, DB passwords, token peppers, bearer tokens, SSH keys,
  archives, APKs, and generated Unity directories must not be committed.
