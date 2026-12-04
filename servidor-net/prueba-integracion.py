"""Ejecutar con la API y una base de desarrollo migrada y cargada con --seed-demo."""
import json
import secrets
import sys
from urllib.error import HTTPError
from urllib.request import Request, urlopen

base = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:3000/api").rstrip("/")


def pedir(method, path, status=200, data=None, token=None):
    headers = {"Accept": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    if data is not None:
        headers["Content-Type"] = "application/json"
    req = Request(base + path, data=None if data is None else json.dumps(data).encode(),
                  headers=headers, method=method)
    try:
        response = urlopen(req, timeout=20)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        assert response.status == status, (method, path, response.status, raw)
        return json.loads(raw) if raw else None


competencias = pedir("GET", "/competencias")
assert len(competencias) >= 12 and all(len(c["_id"]) == 24 for c in competencias)
comp = competencias[0]["_id"]
pagina = pedir("GET", "/iniciativas?size=2")
assert pagina["size"] == 2 and pagina["total"] >= len(pagina["items"]) == 2
assert all(i["visibilidad"] == "Pública" for i in pagina["items"])
assert pedir("GET", "/iniciativas/invalid", 400)["error"]["codigo"] == "ID_INVALIDO"
demo = pedir("POST", "/sesiones", data={"email": "ana@demo.innovation.test", "password": "Demo2026!"})
owner = demo["token"]
sufijo = secrets.token_hex(5)
email = f"integracion-{sufijo}@example.test"
password = secrets.token_urlsafe(20)
registro = pedir("POST", "/usuarios", 201, {"nombre": "Sofía", "apellido1": "Mora",
    "carrera": "Diseño digital", "tipo": "Estudiante", "email": email, "password": password,
    "confirmacionPassword": password, "aceptaTerminos": True})
assert "passwordHash" not in registro
solicitante = pedir("POST", "/sesiones", data={"email": email, "password": password})["token"]
perfil = pedir("PUT", "/usuarios/me", data={"nombre": "Sofía", "apellido1": "Mora",
    "carrera": "Diseño digital", "competencias": [comp], "intereses": ["Diseño", "Inclusión"]},
    token=solicitante)
assert perfil["competencias"][0]["_id"] == comp and perfil["intereses"] == ["Diseño", "Inclusión"]
pedir("POST", "/sesiones", 401, {"email": email, "password": "contraseña incorrecta"})
pedir("GET", "/usuarios/me", 401, token="a" * 43)
datos = {"titulo": f"Mapa de prueba {sufijo}", "tipo": "Reto", "resumen": "Resumen de prueba",
    "descripcion": "Descripción de prueba", "categoria": "Tecnología", "visibilidad": "Pública",
    "cantidadIntegrantes": 2, "competencias": [comp], "etiquetas": ["campus", "mapa"]}
iniciativa = pedir("POST", "/iniciativas", 201, datos, owner)
ruta = "/iniciativas/" + iniciativa["_id"]
pedir("GET", ruta, 404)
pedir("PUT", ruta, 401, datos)
pedir("GET", ruta, 404, token=solicitante)
pedir("PUT", ruta, 403, datos, solicitante)
pedir("PUT", ruta, data={**datos, "etiquetas": ["accesibilidad"]}, token=owner)
pedir("POST", ruta + "/publicacion", token=owner)
detalle = pedir("GET", ruta)
assert detalle["accesoCompleto"] and detalle["competencias"][0]["_id"] == comp
assert detalle["etiquetas"] == ["accesibilidad"]
solicitud = {"competenciaId": comp, "mensaje": "Puedo ayudar.", "rol": "Diseñadora", "disponibilidad": "Tardes"}
errores = pedir("POST", ruta + "/solicitudes", 400, {}, solicitante)["error"]
assert errores["codigo"] == "DATOS_INVALIDOS" and set(errores["detalles"]) == set(solicitud)
s = pedir("POST", ruta + "/solicitudes", 201, solicitud, solicitante)
assert set(s) == {"_id", "iniciativaId", "solicitanteId", "mensaje", "competenciaId",
                  "rol", "disponibilidad", "fechaSolicitud", "estado"}
pedir("POST", ruta + "/solicitudes", 409, solicitud, solicitante)
assert pedir("GET", ruta + "/solicitudes", token=owner)["total"] == 1
sruta = "/solicitudes/" + s["_id"]
pedir("POST", sruta + "/resolucion", 403, {"decision": "Aceptada"}, solicitante)
resuelta = pedir("POST", sruta + "/resolucion", data={"decision": "Aceptada"}, token=owner)
assert resuelta["estado"] == "Aceptada" and resuelta["respuesta"]["decision"] == "Aceptada"
assert pedir("GET", ruta)["espaciosDisponibles"] == 0
assert len(pedir("GET", ruta + "/miembros")) == 2
proyecto = pedir("POST", ruta + "/proyecto", 201, {"nombre": "Mapa", "descripcion": "Mapa navegable",
    "objetivo": "Mejorar la accesibilidad", "fechaInicio": "2026-11-30", "tecnologias": ["React", "SQL Server"]}, owner)
assert pedir("GET", "/proyectos/" + proyecto["_id"])["iniciativaId"] == iniciativa["_id"]
pedir("POST", ruta + "/miembros/" + registro["_id"] + "/retiro", token=owner)
assert len(pedir("GET", ruta + "/miembros")) == 1
assert pedir("DELETE", ruta, token=owner)["estado"] == "Archivada"
pedir("DELETE", "/sesiones/actual", 204, token=solicitante)
pedir("GET", "/usuarios/me", 401, token=solicitante)
print("Integración correcta: catálogo, perfil, publicación, solicitud, equipo, proyecto y cierre de sesión.")
