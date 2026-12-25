# -*- coding: utf-8 -*-
"""Небольшой конвертер подмножества LaTeX в OMML (родные формулы Word)."""

import re
from xml.sax.saxutils import escape

M_NS = 'http://schemas.openxmlformats.org/officeDocument/2006/math'
W_NS = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'

SYMBOLS = {
    'cdot': '\u00b7', 'times': '\u00d7', 'div': '\u00f7', 'pm': '\u00b1',
    'mp': '\u2213', 'le': '\u2264', 'leq': '\u2264', 'ge': '\u2265', 'geq': '\u2265',
    'ne': '\u2260', 'neq': '\u2260', 'approx': '\u2248', 'equiv': '\u2261',
    'to': '\u2192', 'rightarrow': '\u2192', 'infty': '\u221e',
    'ldots': '\u2026', 'dots': '\u2026', 'partial': '\u2202',
    'Delta': '\u0394', 'delta': '\u03b4', 'varepsilon': '\u03b5', 'epsilon': '\u03b5',
    'lambda': '\u03bb', 'mu': '\u03bc', 'sigma': '\u03c3', 'varphi': '\u03c6',
    'phi': '\u03c6', 'pi': '\u03c0', 'alpha': '\u03b1', 'beta': '\u03b2',
    'gamma': '\u03b3', 'omega': '\u03c9', 'Omega': '\u03a9', 'Sigma': '\u03a3',
    'tau': '\u03c4', 'xi': '\u03be', 'eta': '\u03b7', 'kappa': '\u03ba',
    'prime': '\u2032', 'degree': '\u00b0', 'le': '\u2264',
    'quad': '\u2003', 'qquad': '\u2003\u2003', ',': '\u2009', ';': '\u2005',
    ':': '\u2005', '!': '',
}

UPRIGHT_FUNCS = ('sin', 'cos', 'tan', 'exp', 'ln', 'lg', 'log', 'max', 'min',
                 'arctg', 'arcsin', 'lim')

RUN_FONT = ('<w:rPr><w:rFonts w:ascii="Cambria Math" w:hAnsi="Cambria Math" '
            'w:cs="Cambria Math"/><w:sz w:val="28"/><w:szCs w:val="28"/></w:rPr>')


def run(text, upright=False):
    if text == '':
        return ''
    style = '<m:rPr><m:sty m:val="p"/></m:rPr>' if upright else ''
    return ('<m:r>' + style + RUN_FONT +
            '<m:t xml:space="preserve">' + escape(text) + '</m:t></m:r>')


def frac(num, den):
    return '<m:f><m:num>' + num + '</m:num><m:den>' + den + '</m:den></m:f>'


def rad(body, degree=''):
    if degree:
        return ('<m:rad><m:radPr><m:degHide m:val="0"/></m:radPr><m:deg>' + degree +
                '</m:deg><m:e>' + body + '</m:e></m:rad>')
    return ('<m:rad><m:radPr><m:degHide m:val="1"/></m:radPr><m:deg/><m:e>' +
            body + '</m:e></m:rad>')


def ssub(base, sub):
    return '<m:sSub><m:e>' + base + '</m:e><m:sub>' + sub + '</m:sub></m:sSub>'


def ssup(base, sup):
    return '<m:sSup><m:e>' + base + '</m:e><m:sup>' + sup + '</m:sup></m:sSup>'


def ssubsup(base, sub, sup):
    return ('<m:sSubSup><m:e>' + base + '</m:e><m:sub>' + sub + '</m:sub><m:sup>' +
            sup + '</m:sup></m:sSubSup>')


def nary(char, sub, sup, body):
    return ('<m:nary><m:naryPr><m:chr m:val="' + char + '"/><m:limLoc m:val="subSup"/>' +
            '<m:grow m:val="1"/><m:subHide m:val="0"/><m:supHide m:val="0"/></m:naryPr>' +
            '<m:sub>' + sub + '</m:sub><m:sup>' + sup + '</m:sup><m:e>' + body +
            '</m:e></m:nary>')


def delim(beg, end, body):
    return ('<m:d><m:dPr><m:begChr m:val="' + escape(beg) + '"/><m:endChr m:val="' +
            escape(end) + '"/></m:dPr><m:e>' + body + '</m:e></m:d>')


def eqarr(lines):
    return '<m:eqArr>' + ''.join('<m:e>' + l + '</m:e>' for l in lines) + '</m:eqArr>'


def tokenize(src):
    tokens = []
    i = 0
    n = len(src)
    while i < n:
        c = src[i]
        if c == '\\':
            if i + 1 < n and src[i + 1] == '\\':
                tokens.append(('nl', '\\\\'))
                i += 2
                continue
            j = i + 1
            if j < n and src[j].isalpha():
                while j < n and src[j].isalpha():
                    j += 1
                tokens.append(('cmd', src[i + 1:j]))
                i = j
            else:
                tokens.append(('cmd', src[i + 1:i + 2]))
                i += 2
            continue
        if c in '{}_^[]':
            tokens.append((c, c))
            i += 1
            continue
        if c.isspace():
            i += 1
            continue
        j = i
        while j < n and src[j] not in '\\{}_^[]' and not src[j].isspace():
            j += 1
        tokens.append(('text', src[i:j]))
        i = j
    return tokens


class Parser:
    def __init__(self, src):
        self.tokens = tokenize(src)
        self.pos = 0

    def peek(self):
        if self.pos < len(self.tokens):
            return self.tokens[self.pos]
        return (None, None)

    def take(self):
        tok = self.tokens[self.pos]
        self.pos += 1
        return tok

    def parse(self):
        return ''.join(self.seq(set()))

    def seq(self, stops):
        out = []
        while self.pos < len(self.tokens):
            kind, val = self.peek()
            if kind in stops:
                break
            if kind == 'cmd' and val in stops:
                break
            if kind == 'nl':
                break
            atom = self.atom(stops)
            if atom is None:
                break
            atom = self.scripts(atom)
            out.append(atom)
        return out

    def group(self):
        kind, val = self.peek()
        if kind == '{':
            self.take()
            body = ''.join(self.seq({'}'}))
            if self.peek()[0] == '}':
                self.take()
            return body
        atom = self.atom()
        return atom if atom else ''

    def scripts(self, atom):
        sub = None
        sup = None
        while True:
            kind, val = self.peek()
            if kind == '_':
                self.take()
                sub = self.group()
            elif kind == '^':
                self.take()
                sup = self.group()
            else:
                break
        if sub is not None and sup is not None:
            return ssubsup(atom, sub, sup)
        if sub is not None:
            return ssub(atom, sub)
        if sup is not None:
            return ssup(atom, sup)
        return atom

    def atom(self, stops=None):
        if stops is None:
            stops = set()
        kind, val = self.peek()
        if kind is None:
            return None
        if kind == '{':
            return self.group()
        if kind in ('_', '^'):
            self.take()
            return ''
        if kind == 'text':
            self.take()
            return run(val)
        if kind == '[' or kind == ']':
            self.take()
            return run(val)
        if kind == 'nl':
            return None
        if kind == '}':
            return None
        # command
        self.take()
        name = val
        if name == 'frac':
            a = self.group()
            b = self.group()
            return frac(a, b)
        if name == 'sqrt':
            degree = ''
            if self.peek()[0] == '[':
                self.take()
                degree = ''.join(self.seq({']'}))
                if self.peek()[0] == ']':
                    self.take()
            return rad(self.group(), degree)
        if name in ('int', 'sum', 'prod', 'oint'):
            chars = {'int': '\u222b', 'sum': '\u2211', 'prod': '\u220f', 'oint': '\u222e'}
            sub = ''
            sup = ''
            while True:
                kind2, val2 = self.peek()
                if kind2 == '_':
                    self.take()
                    sub = self.group()
                elif kind2 == '^':
                    self.take()
                    sup = self.group()
                else:
                    break
            body = ''.join(self.seq(stops | {'}'}))
            return nary(chars[name], sub, sup, body)
        if name == 'left':
            kind2, beg = self.peek()
            beg_chr = ''
            if kind2 == 'text':
                self.take()
                beg_chr = beg
            elif kind2 == 'cmd':
                self.take()
                beg_chr = SYMBOLS.get(beg, beg)
            body = ''.join(self.seq(stops | {'right'}))
            end_chr = ''
            if self.peek()[1] == 'right':
                self.take()
                kind3, end_tok = self.peek()
                if kind3 == 'text':
                    self.take()
                    end_chr = end_tok
                elif kind3 == 'cmd':
                    self.take()
                    end_chr = SYMBOLS.get(end_tok, end_tok)
            return delim(beg_chr, end_chr, body)
        if name in ('text', 'mathrm', 'mathit', 'mathbf', 'operatorname'):
            kind2, val2 = self.peek()
            if kind2 == '{':
                self.take()
                chars = []
                depth = 1
                while self.pos < len(self.tokens):
                    k, v = self.peek()
                    if k == '{':
                        depth += 1
                    elif k == '}':
                        depth -= 1
                        if depth == 0:
                            self.take()
                            break
                    if k == 'text':
                        chars.append(v)
                    elif k == 'cmd':
                        chars.append(SYMBOLS.get(v, v))
                    elif k == 'nl':
                        chars.append(' ')
                    else:
                        chars.append(v)
                    self.take()
                return run(''.join(chars), upright=True)
            return run(name, upright=True)
        if name in UPRIGHT_FUNCS:
            return run(name, upright=True)
        if name in SYMBOLS:
            return run(SYMBOLS[name])
        if name == '\\':
            return ''
        return run(name)


def omath_xml(latex):
    body = Parser(latex).parse()
    return '<m:oMath xmlns:m="' + M_NS + '" xmlns:w="' + W_NS + '">' + body + '</m:oMath>'


def omath_block_xml(latex_lines, brace=False):
    parts = [Parser(line).parse() for line in latex_lines]
    body = eqarr(parts)
    if brace:
        body = delim('{', '', body)
    return '<m:oMath xmlns:m="' + M_NS + '" xmlns:w="' + W_NS + '">' + body + '</m:oMath>'

