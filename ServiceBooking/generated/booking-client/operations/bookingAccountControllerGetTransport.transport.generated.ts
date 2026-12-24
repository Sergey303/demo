import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingAccountControllerGetTransport.metadata.generated.json";
import type { BookingAccountDto } from "../bookingaccounts/types/BookingAccountDto.generated";
export const bookingAccountControllerGetTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingAccountControllerGetTransport = defineEndpointTransport<{ id: string; }, BookingAccountDto>(bookingAccountControllerGetTransportMetadata);
