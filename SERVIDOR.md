# Publicar la API en el servidor

Guía para correr la API en la instancia de Ubuntu de Lightsail (`UbuntuLicoreria`), donde ya está la base de datos. Mientras la API corra en tu computadora, las fotos se guardan en tu computadora, en `Fotos/`.

No escribas aquí contraseñas ni cadenas de conexión. Esta guía todavía no se ha probado en el servidor.

En los comandos cambia `llave.pem` por tu llave SSH de Lightsail e `IP` por la IP estática.

## 1. Preparar la API en tu computadora

En PowerShell, dentro de la carpeta `Licoreria.Api` que tiene el `.sln`:

```
dotnet publish Licoreria.Api -c Release -r linux-x64 --self-contained -o publicado
scp -i llave.pem -r publicado ubuntu@IP:/home/ubuntu/
scp -i llave.pem -r Fotos ubuntu@IP:/home/ubuntu/
```

## 2. Acomodar las carpetas en el servidor

Entra con `ssh -i llave.pem ubuntu@IP` o con **Connect using SSH**:

```
sudo apt update && sudo apt install -y libicu-dev
sudo useradd --system --no-create-home licoreria
sudo mkdir -p /opt/licoreria-api /var/licoreria/fotos
sudo cp -r ~/publicado/. /opt/licoreria-api/
sudo cp -r ~/Fotos/. /var/licoreria/fotos/
sudo chown -R licoreria:licoreria /opt/licoreria-api /var/licoreria
sudo chmod 600 /opt/licoreria-api/appsettings.json
sudo chmod +x /opt/licoreria-api/Licoreria.Api
rm -rf ~/publicado ~/Fotos
```

Las fotos quedan en `/var/licoreria/fotos`, fuera de la carpeta de la API, para que no se borren al publicar otra versión.

## 3. Dejarla encendida siempre

Crea el archivo con `sudo nano /etc/systemd/system/licoreria-api.service`:

```
[Unit]
Description=API de la licoreria
After=network.target mssql-server.service

[Service]
User=licoreria
WorkingDirectory=/opt/licoreria-api
ExecStart=/opt/licoreria-api/Licoreria.Api
Restart=always
RestartSec=5
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5000
Environment=Imagenes__Carpeta=/var/licoreria/fotos
Environment=TZ=America/Mexico_City

[Install]
WantedBy=multi-user.target
```

`TZ` es importante: el servidor usa la hora UTC, y sin esa línea las ventas y los cortes se guardarían con 6 horas de más.

```
sudo systemctl daemon-reload
sudo systemctl enable --now licoreria-api
sudo journalctl -u licoreria-api -n 30
```

Debe decir `Las fotos se guardan en /var/licoreria/fotos`.

## 4. Probarla sin abrirla a internet

En tu computadora, deja abierta esta ventana:

```
ssh -i llave.pem -L 5000:127.0.0.1:5000 ubuntu@IP
```

En `App.config` de Licoreria_1 pon `ApiBaseUrl` en `http://localhost:5000`, abre el programa y agrega una foto. En el servidor debe aparecer con `sudo ls -R /var/licoreria/fotos`.

## 5. Abrirla para las cajas

No abras el puerto 5000: las contraseñas y las ventas viajarían sin cifrar. Se necesita HTTPS:

1. Un dominio o subdominio que apunte a la IP estática, por ejemplo `api.tudominio.com`.
2. Un servidor web delante de la API, como Caddy, que obtiene el certificado solo. Su archivo `Caddyfile` queda así:

   ```
   api.tudominio.com {
       reverse_proxy 127.0.0.1:5000
   }
   ```

   Con Nginx, agrega `client_max_body_size 10m;`, porque rechaza las fotos de más de 1 MB.
3. En Lightsail, pestaña **Networking**, abre solo los puertos 80 y 443.
4. En cada caja, `ApiBaseUrl` con `https://api.tudominio.com`.

## 6. Seguridad y respaldo

- Puertos 22 (SSH) y 1433 (SQL Server): en **Networking**, permite solo tu IP. Cuando todas las cajas usen la API del servidor, cierra el 1433 a internet.
- Activa **Automatic snapshots** en la pestaña **Snapshots**. Respalda juntas la base de datos y las fotos.

## Publicar una versión nueva

Repite el paso 1 sin la línea de `Fotos`. Después, en el servidor:

```
sudo systemctl stop licoreria-api
sudo cp -r ~/publicado/. /opt/licoreria-api/
sudo chown -R licoreria:licoreria /opt/licoreria-api
sudo systemctl start licoreria-api
rm -rf ~/publicado
```
