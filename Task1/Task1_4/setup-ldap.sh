#!/usr/bin/env bash

KEYCLOAK_URL="http://localhost:8080"
REALM="reports-realm"
ADMIN_USER="admin"
ADMIN_PASSWORD="admin"

echo "Getting admin token..."

TOKEN_RESPONSE=$(curl -s -X POST "$KEYCLOAK_URL/realms/master/protocol/openid-connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  --data-urlencode "username=$ADMIN_USER" \
  --data-urlencode "password=$ADMIN_PASSWORD" \
  --data-urlencode "grant_type=password" \
  --data-urlencode "client_id=admin-cli")

# 👉 вытаскиваем access_token через sed
TOKEN=$(echo "$TOKEN_RESPONSE" | sed -n 's/.*"access_token":"\([^"]*\)".*/\1/p')

if [[ -z "$TOKEN" ]]; then
  echo "Failed to get token"
  echo "$TOKEN_RESPONSE"
  exit 1
fi

echo "Token OK"

# -----------------------------
# CREATE LDAP
# -----------------------------
echo "Creating LDAP..."

curl -s -X POST "$KEYCLOAK_URL/admin/realms/$REALM/components" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  --data-raw "{
    \"name\": \"openldap\",
    \"providerId\": \"ldap\",
    \"providerType\": \"org.keycloak.storage.UserStorageProvider\",
    \"config\": {
      \"enabled\": [\"true\"],
      \"priority\": [\"0\"],
      \"importEnabled\": [\"true\"],
      \"editMode\": [\"READ_ONLY\"],
      \"vendor\": [\"other\"],
      \"usernameLDAPAttribute\": [\"uid\"],
      \"rdnLDAPAttribute\": [\"uid\"],
      \"uuidLDAPAttribute\": [\"uid\"],
      \"userObjectClasses\": [\"inetOrgPerson,organizationalPerson\"],
      \"connectionUrl\": [\"ldap://openldap:389\"],
      \"usersDn\": [\"ou=People,dc=example,dc=com\"],
      \"authType\": [\"simple\"],
      \"bindDn\": [\"cn=admin,dc=example,dc=com\"],
      \"bindCredential\": [\"admin\"],
      \"searchScope\": [\"1\"]
    }
  }"

echo "LDAP created"

# -----------------------------
# GET LDAP ID (без jq)
# -----------------------------
echo "Getting LDAP ID..."

COMPONENTS=$(curl -s "$KEYCLOAK_URL/admin/realms/$REALM/components" \
  -H "Authorization: Bearer $TOKEN")

LDAP_ID=$(echo "$COMPONENTS" | sed -n 's/.*"id":"\([^"]*\)".*"name":"openldap".*/\1/p')

if [[ -z "$LDAP_ID" ]]; then
  echo "LDAP ID not found"
  echo "$COMPONENTS"
  exit 1
fi

echo "LDAP_ID=$LDAP_ID"

# -----------------------------
# GROUP MAPPER
# -----------------------------
echo "Creating group mapper..."

curl -s -X POST "$KEYCLOAK_URL/admin/realms/$REALM/components" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  --data-raw "{
    \"name\": \"group-mapper\",
    \"providerId\": \"group-ldap-mapper\",
    \"providerType\": \"org.keycloak.storage.ldap.mappers.LDAPStorageMapper\",
    \"parentId\": \"$LDAP_ID\",
    \"config\": {
      \"groups.dn\": [\"ou=Groups,dc=example,dc=com\"],
      \"group.name.ldap.attribute\": [\"cn\"],
      \"group.object.classes\": [\"groupOfNames\"],
      \"membership.ldap.attribute\": [\"member\"],
      \"membership.user.ldap.attribute\": [\"uid\"],
      \"mode\": [\"READ_ONLY\"]
    }
  }"

echo "Group mapper OK"

# -----------------------------
# ROLE MAPPER
# -----------------------------
echo "Creating role mapper..."

curl -s -X POST "$KEYCLOAK_URL/admin/realms/$REALM/components" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  --data-raw "{
    \"name\": \"role-mapper\",
    \"providerId\": \"role-ldap-mapper\",
    \"providerType\": \"org.keycloak.storage.ldap.mappers.LDAPStorageMapper\",
    \"parentId\": \"$LDAP_ID\",
    \"config\": {
      \"roles.dn\": [\"ou=Groups,dc=example,dc=com\"],
      \"role.name.ldap.attribute\": [\"cn\"],
      \"role.object.classes\": [\"groupOfNames\"],
      \"membership.ldap.attribute\": [\"member\"],
      \"membership.user.ldap.attribute\": [\"uid\"],
      \"mode\": [\"READ_ONLY\"],
      \"use.realm.roles.mapping\": [\"true\"]
    }
  }"

echo "Role mapper OK"

echo "DONE"