FROM maven:3.9-eclipse-temurin-21 AS dependencias
WORKDIR /build
COPY pom.xml .
RUN mvn -B -ntp org.apache.maven.plugins:maven-dependency-plugin:3.9.0:copy-dependencies \
    -DincludeScope=runtime -DexcludeGroupIds=org.slf4j,com.fasterxml.jackson.core

FROM quay.io/keycloak/keycloak:26.8
COPY --from=dependencias /build/target/dependency/ /opt/keycloak/providers/
COPY comercio-realm.json /opt/keycloak/data/import/
CMD ["start", "--http-enabled=true", "--cache=local", "--db=mssql", "--import-realm"]
