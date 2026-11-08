## Дизайн и Figma
- Макеты — в Figma, файл https://www.figma.com/design/7xB5kCyofkY6roTxF7FLBU/GPS-%D0%A2%D1%80%D0%B0%D1%82%D1%8B (fileKey `7xB5kCyofkY6roTxF7FLBU`), страница «Page 1». Чужие страницы не трогать.
- С Figma — только через MCP-сервер `figma-console`; своих скриптов не писать.
- В каждый вызов с параметром fileKey передавать `7xB5kCyofkY6roTxF7FLBU`; `figma_navigate` не вызывать.
- Асинхронный API: setCurrentPageAsync, getNodeByIdAsync; у больших figma_execute — timeout до 300000.
- После каждого экрана — снимок и проверка: наложения, обрезанный текст, цифры по docs/design.md.
- В итоге — раздел «Сбои и отступления»: ошибки инструментов, упавшие попытки, расхождения с ТЗ, что не проверено.