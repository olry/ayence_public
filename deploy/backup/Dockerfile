FROM alpine:3.20
RUN apk add --no-cache postgresql16-client rclone tzdata
COPY backup/backup.sh backup/restore.sh /usr/local/bin/
RUN chmod +x /usr/local/bin/backup.sh /usr/local/bin/restore.sh
VOLUME /backups
ENTRYPOINT ["/usr/local/bin/backup.sh"]
CMD ["daemon"]
