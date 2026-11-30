// El ejecutor proporciona Playwright y Chrome, Vite escucha en el origen permitido por la API.
const { chromium } = require('playwright-core')

async function verificar() {
  const browser = await chromium.launch({
    executablePath: process.env.CHROME_PATH || '/usr/bin/google-chrome',
    headless: true,
  })
  try {
    const page = await browser.newPage()
    await page.goto('http://localhost:5173/catalogo')
    await page.getByRole('link', { name: 'Huerto universitario', exact: true }).click({ timeout: 15000 })
    await page.getByRole('heading', { name: 'Huerto universitario', exact: true }).waitFor()
    await page.goto('http://localhost:5173/ingresar')
    await page.getByLabel('Correo electrónico').fill('ana@demo.innovation.test')
    await page.locator('input[type=password]').fill('Demo2026!')
    await page.getByRole('button', { name: 'Ingresar', exact: true }).click()
    await page.waitForURL(url => !url.pathname.endsWith('/ingresar'), { timeout: 10000 })
    await page.goto('http://localhost:5173/perfil')
    await page.getByText('ana@demo.innovation.test', { exact: true }).waitFor({ timeout: 10000 })
    console.log('React: catálogo, detalle, inicio de sesión y perfil correctos.')
  } finally {
    await browser.close()
  }
}

verificar().catch(error => {
  console.error(error)
  process.exitCode = 1
})
