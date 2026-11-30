FROM ubuntu:24.04@sha256:562111b88caa79c71391c0c4d3c2114a7d5c35915c20561fd893cb1e07929e6b

ENV HOME=/home/rooftop
WORKDIR /srv/rooftop
COPY Builds/PR7_LinuxServer/ ./
COPY --chmod=755 deploy/run-server.sh /usr/local/bin/rooftop-server

RUN groupadd --gid 10001 rooftop \
    && useradd --uid 10001 --gid rooftop --create-home rooftop \
    && install -d -o rooftop -g rooftop /home/rooftop/.steam/sdk64 \
    && chmod 755 ./Rooftop.x86_64

USER 10001:10001
EXPOSE 7777/udp 27015/udp
ENTRYPOINT ["/usr/local/bin/rooftop-server"]
