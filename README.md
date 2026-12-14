# Confluences

- `confluences-core/` : backend .NET 6 (API, IdentityServer, MVC) + PostgreSQL, lancés avec Docker
- `confluences-frontend-baseemploi/` : frontend Vue 3 / Vite

## Prérequis

- Docker + plugin `docker compose`
- Node.js / npm

Le SDK .NET n'est **pas** nécessaire : tout se compile dans des conteneurs Docker.

### Installer Docker sur Pop!_OS 24.04 (une seule fois)

Le script officiel `get.docker.com` détecte mal Pop!_OS (il installe le dépôt Debian). Il faut utiliser le dépôt Ubuntu `noble` :

```bash
sudo install -m 0755 -d /etc/apt/keyrings
sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
echo "deb [arch=amd64 signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu noble stable" | sudo tee /etc/apt/sources.list.d/docker.list
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
sudo usermod -aG docker $USER
```

Puis se déconnecter / reconnecter (ou `newgrp docker` dans le terminal courant).

## Lancer l'application en local

### 1. Backend (Docker)

```bash
cd confluences-core
APPDATA=$HOME/.config docker compose up -d --build
```

> `APPDATA=...` est nécessaire sous Linux : le `docker-compose.override.yml` monte `${APPDATA}/Microsoft/UserSecrets` (variable Windows).

| Service         | URL                    |
|-----------------|------------------------|
| IdentityServer  | http://localhost:5000  |
| API             | http://localhost:5001  |
| MVC             | http://localhost:5002  |
| PostgreSQL      | `localhost:5434` (user `postgres`, base `Confluences`) |

Commandes utiles :

```bash
docker compose ps                                       # état des conteneurs
docker compose logs -f api                              # logs de l'API
APPDATA=$HOME/.config docker compose up -d --build api  # reconstruire uniquement l'API
docker compose down                                     # tout arrêter
```

### 2. Frontend

```bash
cd confluences-frontend-baseemploi
npm install     # la première fois
npm run dev
```

Puis ouvrir http://localhost:8080.

## Mise en ligne sur Jelastic

Le script `confluences-core/publish.sh` compile une application en mode Release (dans un conteneur .NET 6) et produit directement le `.zip` à déployer :

```bash
cd confluences-core
./publish.sh api    # -> publish_api.zip
./publish.sh mvc    # -> publish_mvc.zip
./publish.sh idp    # -> publish_idp.zip
./publish.sh all    # -> les trois
```

Puis sur Jelastic : **Deployment Manager** → **Upload** du zip → **Deploy to** le nœud .NET correspondant.

Les `.zip` ne sont pas versionnés (voir `.gitignore`).
