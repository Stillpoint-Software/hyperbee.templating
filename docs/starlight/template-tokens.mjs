import { definePlugin, ExpressiveCodeAnnotation } from '@astrojs/starlight/expressive-code';
import { h } from '@astrojs/starlight/expressive-code/hast';

// Colors template tokens such as {{name}} in every code block, also inside C# strings and JSON,
// where the highlighter of the host language sees only text. The colors are in hyperbee.css.

const keywords = /^(\s*)(\/?(?:if|else|each|while)\b)/i;

// Finds {{ }}, #{ } and ${ } tokens. Returns [start, end, class] ranges for the whole text.
export function findTokens(text) {
  const ranges = [];

  for (let at = 0; at < text.length; at++) {
    const open = openerAt(text, at);
    if (!open) continue;

    const close = open === '{{' ? '}}' : '}';
    const end = findClose(text, at + open.length, open, close);
    if (end < 0) continue;

    const token = [];
    addToken(text, at, end, open.length, close.length, token);
    ranges.push(...fillGaps(token, at, end));
    at = end - 1;
  }

  return ranges;
}

// Covers the spaces and punctuation between the parts, so that a token has one unbroken background.
function fillGaps(parts, start, end) {
  const filled = [];
  let at = start;
  for (const part of parts.sort((a, b) => a[0] - b[0])) {
    if (part[0] > at) filled.push([at, part[0], 'text']);
    filled.push(part);
    at = part[1];
  }
  if (at < end) filled.push([at, end, 'text']);
  return filled;
}

function openerAt(text, at) {
  if (text.startsWith('{{', at)) {
    // ${{ name }} belongs to other tools, but ${{x => ...}} is a price. {{Error (1):name}} is output.
    const foreign = text[at - 1] === '$' && !/^\{\{\s*\w+\s*=>/.test(text.slice(at, at + 60));
    return foreign || text.startsWith('{{Error (', at) ? undefined : '{{';
  }
  return /^[#$]\{\s*[A-Za-z]\w*\s*\}/.test(text.slice(at, at + 60)) ? text.slice(at, at + 2) : undefined;
}

function findClose(text, from, open, close) {
  let depth = 0;
  for (let i = from; i < text.length; i++) {
    if (open === '{{' && text.startsWith('{{', i)) {
      depth++;
      i++;
    } else if (text.startsWith(close, i)) {
      if (depth === 0) return i + close.length;
      depth--;
      i += close.length - 1;
    }
  }
  return -1;
}

function addToken(text, start, end, openLength, closeLength, ranges) {
  const from = start + openLength;
  const to = end - closeLength;
  ranges.push([start, from, 'delimiter'], [to, end, 'delimiter']);

  let at = from;
  const keyword = keywords.exec(text.slice(from, to));
  if (keyword) {
    ranges.push([from + keyword[1].length, from + keyword[0].length, 'keyword']);
    at = from + keyword[0].length;
  }

  // name:value and each item:expression
  const target = /^\s*([A-Za-z]\w*)\s*:/.exec(text.slice(at, to));
  if (target) {
    const name = at + target[0].indexOf(target[1]);
    ranges.push([name, name + target[1].length, 'name']);
    at += target[0].length;
  }

  if (text.startsWith('{{', at)) {
    const inner = findClose(text, at + 2, '{{', '}}');
    if (inner > 0 && inner <= to) return addToken(text, at, inner, 2, 2, ranges);
  }

  addExpression(text, at, to, ranges);
}

function addExpression(text, from, to, ranges) {
  const body = text.slice(from, to);
  const isLambda = body.includes('=>');
  const parts = /(\\?"(?:[^"\\]|\\[^"])*\\?"|'[^']*')|(\b\d+(?:\.\d+)?m?\b)|(=>)|([A-Za-z_]\w*)(?=\s*\()|([A-Za-z_]\w*)/g;

  for (const match of body.matchAll(parts)) {
    const [whole, string, number, arrow, method, word] = match;
    const kind = string ? 'string'
      : number ? 'number'
      : arrow ? 'keyword'
      : method ? 'method'
      : word && (!isLambda || body[match.index - 1] === '.') ? 'name'
      : 'text';
    ranges.push([from + match.index, from + match.index + whole.length, kind]);
  }
}

class TemplateToken extends ExpressiveCodeAnnotation {
  constructor(kind, inlineRange) {
    super({ inlineRange, renderPhase: 'latest' });
    this.kind = kind;
  }

  render({ nodesToTransform }) {
    return nodesToTransform.map((node) => h(`span.hb-token.hb-${this.kind}`, node));
  }
}

export const templateTokens = () =>
  definePlugin({
    name: 'Template tokens',
    hooks: {
      annotateCode: ({ codeBlock }) => {
        const lines = codeBlock.getLines();
        const text = lines.map((line) => line.text).join('\n');
        const ranges = findTokens(text);

        let lineStart = 0;
        for (const line of lines) {
          const lineEnd = lineStart + line.text.length;
          for (const [start, end, kind] of ranges) {
            const columnStart = Math.max(start, lineStart) - lineStart;
            const columnEnd = Math.min(end, lineEnd) - lineStart;
            if (columnStart < columnEnd) line.addAnnotation(new TemplateToken(kind, { columnStart, columnEnd }));
          }
          lineStart = lineEnd + 1;
        }
      },
    },
  });
