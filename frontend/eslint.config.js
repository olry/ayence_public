import js from '@eslint/js'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import globals from 'globals'
import tseslint from 'typescript-eslint'

const layers = {
  meta: { type: 'problem', docs: { description: 'Keep imports flowing app -> features -> shared' } },
  create(context) {
    const file = context.filename.replaceAll('\\', '/')
    const m = file.match(/\/src\/(app|features|shared)\/(?:([^/]+)\/)?/)
    if (!m) return {}
    const fromLayer = m[1]
    const fromFeature = fromLayer === 'features' ? m[2] : null

    function check(node, source) {
      let target = null
      if (source.startsWith('@/')) target = source.slice(2)
      else if (source.startsWith('.')) {
        const dir = file.slice(0, file.lastIndexOf('/'))
        const abs = new URL(source, `file://${dir}/`).pathname
        const i = abs.indexOf('/src/')
        if (i < 0) return
        target = abs.slice(i + 5)
      }
      if (!target) return
      const t = target.match(/^(app|features|shared)(?:\/([^/]+))?/)
      if (!t) return
      const toLayer = t[1]
      const toFeature = toLayer === 'features' ? t[2] : null
      const ok =
        (fromLayer === 'app') ||
        (fromLayer === 'features' && (toLayer === 'shared' || (toLayer === 'features' && toFeature === fromFeature))) ||
        (fromLayer === 'shared' && toLayer === 'shared')
      if (!ok) context.report({ node, message: `${fromLayer}${fromFeature ? '/' + fromFeature : ''} must not import from ${toLayer}${toFeature ? '/' + toFeature : ''}` })
    }

    return {
      ImportDeclaration(node) { check(node, node.source.value) },
      ImportExpression(node) { if (node.source.type === 'Literal') check(node, String(node.source.value)) },
    }
  },
}

export default tseslint.config(
  { ignores: ['dist', 'coverage', 'node_modules'] },
  {
    files: ['src/**/*.{ts,tsx}'],
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    languageOptions: { ecmaVersion: 2022, globals: globals.browser },
    plugins: { 'react-hooks': reactHooks, 'react-refresh': reactRefresh, ayence: { rules: { layers } } },
    rules: {
      ...reactHooks.configs.recommended.rules,
      'no-empty': ['error', { allowEmptyCatch: true }],
      'react-refresh/only-export-components': ['warn', { allowConstantExport: true }],
      'ayence/layers': 'error',
      '@typescript-eslint/no-unused-vars': ['error', { argsIgnorePattern: '^_', varsIgnorePattern: '^_', ignoreRestSiblings: true }],
      '@typescript-eslint/consistent-type-imports': ['error', { fixStyle: 'inline-type-imports' }],
      'no-restricted-syntax': [
        'error',
        { selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']", message: 'Render text, never HTML strings.' },
      ],
      'no-restricted-globals': ['error', { name: 'localStorage', message: 'Use shared/lib/storage.' }],
    },
  },
  {
    files: ['src/**/*Provider.tsx', 'src/app/providers.tsx', 'src/features/auth/slides.tsx'],
    rules: { 'react-refresh/only-export-components': 'off' },
  },
  {
    files: ['src/**/*.test.{ts,tsx}', 'src/test/**'],
    languageOptions: { globals: { ...globals.browser, ...globals.node } },
    rules: { 'react-refresh/only-export-components': 'off' },
  },
)
