const fs = require('fs');

const spec = JSON.parse(fs.readFileSync('Curl.json', 'utf8'));
const lines = [];

function describeBody(op) {
  const content = op.requestBody && op.requestBody.content;
  if (!content) return 'none';
  const first = Object.values(content)[0];
  if (!first || !first.schema) return 'none';
  const schema = first.schema;
  if (schema.$ref) return schema.$ref.replace('#/components/schemas/', '');
  if (schema.type === 'array' && schema.items) {
    return 'array<' + (schema.items.$ref ? schema.items.$ref.replace('#/components/schemas/', '') : schema.items.type) + '>';
  }
  return schema.type || JSON.stringify(schema);
}

function describeParams(op) {
  if (!op.parameters || op.parameters.length === 0) return 'none';
  return op.parameters
    .map((p) => `${p.name}(${p.in},${(p.schema && p.schema.type) || '?'},default=${p.schema ? p.schema.default : ''})`)
    .join(' | ');
}

for (const path of ['/api/documents', '/api/documents/{id}', '/api/Chat/Chat', '/api/Chat', '/api/Chat/{id}']) {
  for (const [method, op] of Object.entries(spec.paths[path])) {
    lines.push(`=== ${method.toUpperCase()} ${path}`);
    lines.push(`  body: ${describeBody(op)}`);
    lines.push(`  params: ${describeParams(op)}`);
    for (const [code, res] of Object.entries(op.responses || {})) {
      const content = res.content;
      let schemaName = 'none';
      if (content) {
        const first = Object.values(content)[0];
        if (first && first.schema) {
          schemaName = first.schema.$ref
            ? first.schema.$ref.replace('#/components/schemas/', '')
            : first.schema.type;
        }
      }
      lines.push(`  ${code} -> ${schemaName}`);
    }
  }
}

lines.push('');
lines.push('--- SCHEMAS ---');
for (const [name, schema] of Object.entries(spec.components.schemas)) {
  if (!/Document|FileType|FileStatus|PagedResult|Conversation|MessageEnum/.test(name)) continue;
  if (/ApiResponse$/.test(name)) {
    lines.push(`${name}: envelope{isSuccess,value,message,errors,statusCode}`);
    continue;
  }
  lines.push(`${name}: ${JSON.stringify(schema)}`);
}

fs.writeFileSync('.tmp-contract.txt', lines.join('\n'));
console.log(lines.join('\n'));
