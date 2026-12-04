const { chromium } = require('playwright-core')
const { randomBytes } = require('node:crypto')

const origen = 'http://localhost:5173'
const clave = 'PruebaBrowser!2026'

async function ingresar(pagina, email, password) {
  await pagina.goto(origen + '/ingresar')
  await pagina.locator('[name=email]').fill(email)
  await pagina.locator('[name=password]').fill(password)
  await pagina.getByRole('button', { name: 'Ingresar', exact: true }).click()
  await pagina.waitForURL(url => url.pathname !== '/ingresar')
}

async function confirmar(pagina, nombre) {
  const dialogo = pagina.getByRole('dialog')
  await dialogo.getByRole('button', { name: nombre, exact: true }).click()
  await dialogo.waitFor({ state: 'hidden' })
}

async function solicitar(pagina, iniciativa, mensaje) {
  await pagina.goto(iniciativa)
  await pagina.getByRole('link', { name: 'Solicitar participación' }).click()
  await pagina.getByLabel('Mensaje de presentación').fill(mensaje)
  const competencia = pagina.locator('[name=competenciaId]')
  await competencia.locator('option').nth(1).waitFor({ state: 'attached' })
  await competencia.selectOption({ index: 1 })
  await pagina.getByLabel('Rol deseado').fill('Diseñadora')
  await pagina.getByLabel('Disponibilidad').fill('Tardes')
  await pagina.getByRole('button', { name: 'Enviar solicitud' }).click()
  await pagina.waitForURL(/\/solicitudes\/[a-f0-9]{24}$/)
  return pagina.url()
}

async function verificar() {
  const browser = await chromium.launch({
    executablePath: process.env.CHROME_PATH || '/usr/bin/google-chrome',
    headless: true,
  })
  try {
    const dueño = await browser.newPage()
    const persona = await browser.newPage()
    for (const page of [dueño, persona]) page.setDefaultTimeout(15000)
    await dueño.goto(origen + '/catalogo')
    await dueño.getByRole('link', { name: 'Huerto universitario', exact: true }).click()
    await dueño.getByRole('heading', { name: 'Huerto universitario', exact: true }).waitFor()
    await ingresar(dueño, 'ana@demo.innovation.test', 'Demo2026!')

    const sufijo = randomBytes(5).toString('hex')
    const email = `navegador-${sufijo}@example.test`
    await persona.goto(origen + '/registro')
    await persona.locator('[name=nombre]').fill('Sara')
    await persona.locator('[name=apellido1]').fill('Solís')
    await persona.locator('[name=carrera]').fill('Diseño digital')
    await persona.locator('[name=tipo]').selectOption('Estudiante')
    await persona.locator('[name=email]').fill(email)
    await persona.locator('[name=password]').fill(clave)
    await persona.locator('[name=confirmacionPassword]').fill(clave)
    await persona.getByRole('checkbox').check()
    await persona.getByRole('button', { name: 'Registrarme' }).click()
    await persona.waitForURL('**/ingresar')
    await ingresar(persona, email, clave)
    await persona.goto(origen + '/perfil')
    await persona.getByText(email, { exact: true }).waitFor()

    const titulo = `Iniciativa de navegador ${sufijo}`
    await dueño.goto(origen + '/iniciativas/nueva')
    await dueño.locator('[name=titulo]').fill(titulo)
    await dueño.locator('[name=categoria]').selectOption('Tecnología')
    await dueño.locator('[name=resumen]').fill('Proyecto de prueba de accesibilidad.')
    await dueño.locator('[name=descripcion]').fill('Diseñar un recorrido accesible para el campus.')
    await dueño.getByRole('button', { name: 'Guardar borrador' }).click()
    await dueño.waitForURL(/\/iniciativa\/[a-f0-9]{24}$/)
    const iniciativa = dueño.url()
    await dueño.getByRole('link', { name: 'Editar iniciativa' }).click()
    await dueño.locator('[name=titulo]').fill(titulo + ' editada')
    await dueño.getByRole('button', { name: 'Guardar cambios' }).click()
    await dueño.getByRole('heading', { name: titulo + ' editada', exact: true }).waitFor()
    await dueño.getByRole('button', { name: 'Publicar iniciativa' }).click()
    await confirmar(dueño, 'Publicar')
    await dueño.getByText('Iniciativa publicada.', { exact: true }).waitFor()
    await persona.goto(origen + '/catalogo')
    await persona.getByRole('link', { name: titulo + ' editada', exact: true }).waitFor()

    const primera = await solicitar(persona, iniciativa, 'Puedo ayudar con el diseño.')
    await persona.goto(origen + '/solicitudes')
    await persona.locator(`a[href="${new URL(primera).pathname}"]`).first().click()
    await persona.getByRole('link', { name: 'Editar solicitud' }).click()
    await persona.getByLabel('Mensaje de presentación').fill('Puedo ayudar con diseño inclusivo.')
    await persona.getByRole('button', { name: 'Guardar cambios' }).click()
    await persona.getByText('Puedo ayudar con diseño inclusivo.', { exact: true }).waitFor()
    await persona.getByRole('button', { name: 'Cancelar solicitud', exact: true }).click()
    await confirmar(persona, 'Sí, cancelar solicitud')
    await persona.getByText('Cancelada', { exact: true }).first().waitFor()

    const segunda = await solicitar(persona, iniciativa, 'Puedo colaborar nuevamente.')
    await dueño.goto(iniciativa + '/solicitudes')
    await dueño.locator(`a[href="${new URL(segunda).pathname}"]`).first().click()
    await dueño.getByRole('button', { name: 'Aceptar solicitud', exact: true }).click()
    await confirmar(dueño, 'Aceptar solicitud')
    await dueño.getByText('Aceptada', { exact: true }).first().waitFor()
    await dueño.goto(iniciativa)
    await dueño.getByRole('button', { name: 'Eliminar o archivar' }).click()
    await confirmar(dueño, 'Archivar')
    await dueño.getByText('Iniciativa archivada. Se conserva su historial.', { exact: true }).waitFor()

    console.log('React: registro, inicio de sesión, iniciativas y solicitudes comprobados.')
  } finally {
    await browser.close()
  }
}

verificar().catch(error => {
  console.error(error)
  process.exitCode = 1
})
