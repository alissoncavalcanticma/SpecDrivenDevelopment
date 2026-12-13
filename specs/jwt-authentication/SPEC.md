# SPEC.md
## Objetivo

---

## Requisitos de negócio

- Usuários devem conseguir realizar login
- Endpoints protegidos devem exigir autenticação
- Tokens devem possuir expirtação
- Apenas usuários autenticados podem acessar rotas protegidas

---

## Restrições

- Utilizar JWT Bearer Autentication
- Não utilizar OAuth
- Não utilizar ASP.Net Identity
- Não alterar funcionalidades existentes do CRUD

--- 

## Critérios de Aceitação

- Endpoint /login retorna token JWT válido
- Rotas protegidas retornam 401 sem token
- Token válido permite acesso aos endpoints
- Token expirado deve ser rejeitado